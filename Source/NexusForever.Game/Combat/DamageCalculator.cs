using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.GameTable.Static;
using NexusForever.Shared;
using NexusForever.Network.World.Combat;

namespace NexusForever.Game.Combat
{
    public sealed class DamageCalculator : IDamageCalculator
    {
        #region Dependency Injection

        private readonly ILogger<DamageCalculator> log;
        private readonly IGameTableManager gameTableManager;
        private readonly IDamageDescription damageDescription;
        private readonly IFactory<IDamageDescription> damageDescriptionFactory;

        public DamageCalculator(
            ILogger<DamageCalculator> log,
            IGameTableManager gameTableManager,
            IDamageDescription damageDescription,
            IFactory<IDamageDescription> damageDescriptionFactory)
        {
            this.log                      = log;
            this.gameTableManager         = gameTableManager;
            this.damageDescription        = damageDescription;
            this.damageDescriptionFactory = damageDescriptionFactory;
        }

        #endregion

        /// <summary>
        /// Returns the calculated damage and updates the referenced <see cref="ISpellTargetEffectInfo"/> appropriately.
        /// </summary>
        /// <remarks>
        /// TODO: This should probably return an instance of a Class which describes all the damage done to both entities. Attackers can have reflected damage from this, etc.
        /// </remarks>
        public void CalculateDamage(ISpellEffectExecutorContext executorContext, IUnitEntity victim)
        {
            damageDescription.DamageType   = executorContext.SpellTargetEffectInfo.Entry.DamageType;
            damageDescription.CombatResult = CombatResult.Hit;

            var castData = new CombatLogCastData
            {
                CasterId     = executorContext.SpellExecutorContext.Spell.Caster.Guid,
                TargetId     = victim.Guid,
                SpellId      = executorContext.SpellExecutorContext.Spell.Parameters.SpellInfo.Entry.Id, // TODO: This was updated in order to use ISpell, check if correct
                CombatResult = damageDescription.CombatResult
            };

            Spell4HitResultFlags hitResultFlags = executorContext.SpellExecutorContext.Spell.Parameters.SpellInfo.BaseInfo.HitResult?.Flags ?? Spell4HitResultFlags.None;

            if (CalculateDeflect(hitResultFlags, executorContext.SpellExecutorContext.Spell.Caster, victim))
            {
                damageDescription.CombatResult = CombatResult.Avoid;
                executorContext.SpellExecutorContext.AddCombatLog(new CombatLogDeflect
                    {
                        BMultiHit = false,
                        CastData  = castData
                    });
                return;
            }

            IUnitEntity caster         = executorContext.SpellExecutorContext.Spell.Caster;
            Spell4EffectsEntry entry   = executorContext.SpellTargetEffectInfo.Entry;
            Spell4BaseEntry spellBase  = executorContext.SpellExecutorContext.Spell.Parameters.SpellInfo.BaseInfo.Entry;

            uint damage = CalculateBaseDamage(caster, victim, entry, spellBase.School, executorContext.SpellExecutorContext.Spell.Parameters.ItemInfo);
            damageDescription.RawDamage       = damage;
            damageDescription.RawScaledDamage = damage;

            CalculateHit(damageDescription, damage, hitResultFlags, caster, victim, victim.Shield);

            if (CalculateMultiHit((SpellType)spellBase.Spell4SpellTypesIdSpellType, caster))
            {
                uint multiHitDamage = CalculateMultiHitDamage(damage, entry, caster);

                IDamageDescription multiHit = damageDescriptionFactory.Resolve();
                multiHit.DamageType      = damageDescription.DamageType;
                multiHit.CombatResult    = CombatResult.Hit;
                multiHit.RawDamage       = multiHitDamage;
                multiHit.RawScaledDamage = multiHitDamage;

                // Armor, crit, glance and shield act on the second hit the same way as on the first; this is an assumption.
                // The shield left after the first hit is what the second hit can use.
                CalculateHit(multiHit, multiHitDamage, hitResultFlags, caster, victim, victim.Shield - damageDescription.ShieldAbsorbAmount);
                damageDescription.MultiHit = multiHit;
            }

            executorContext.SetDamage(damageDescription);

            // TODO: Queue Proc Events*/
        }

        /// <summary>
        /// Returns the heal of a <see cref="Spell4EffectsEntry"/> on the supplied target, before crit and variance.
        /// </summary>
        /// <remarks>
        /// This is calculated once per cast, every tick of a heal over time uses the same amount.
        /// </remarks>
        public float CalculateBaseHeal(ISpell spell, IUnitEntity target, Spell4EffectsEntry entry)
        {
            IUnitEntity caster = spell.Caster;

            float heal = CalculateBaseAmount(caster, target, entry, spell.Parameters.ItemInfo);

            // Intensity adds to the outgoing healing multiplier, it is not a factor of its own.
            if ((entry.Flags & SpellEffectFlags.NoHealingMultiplier) == 0)
                heal *= caster.GetPropertyValue(Property.HealingMultiplierOutgoing) + GetRatingPercentMod(Property.RatingIntensity, caster);

            heal *= target.GetPersonalHealingMultiplier(caster.Guid);

            // A summoned unit also receives the bonus its owner has.
            if (target.SummonerGuid != null && target.Map.GetEntity<IWorldEntity>(target.SummonerGuid.Value) is IUnitEntity owner)
                heal *= owner.GetPersonalHealingMultiplier(caster.Guid);

            // Hope scales with the missing share of the target's health.
            float healthShare = target.MaxHealth > 0u ? (float)target.Health / target.MaxHealth : 1f;
            heal *= 1f + GetRatingPercentMod(Property.RatingHope, caster) * (1f - healthShare);

            return heal;
        }

        /// <summary>
        /// Calculate a single application of a heal or shield heal on the supplied target and add the result to the <see cref="ISpellEffectExecutorContext"/>.
        /// </summary>
        public void CalculateHeal(ISpellEffectExecutorContext executorContext, IUnitEntity target)
        {
            ISpell spell             = executorContext.SpellExecutorContext.Spell;
            Spell4EffectsEntry entry = executorContext.SpellTargetEffectInfo.Entry;
            float heal               = executorContext.SpellTargetEffectInfo.BaseHeal;

            uint missingHealth = target.MaxHealth - Math.Min(target.Health, target.MaxHealth);
            uint missingShield = target.MaxShieldCapacity - Math.Min(target.Shield, target.MaxShieldCapacity);

            CalculateHealHit(damageDescription, heal, missingHealth, missingShield, spell, target, entry);

            if (CalculateMultiHit((SpellType)spell.Parameters.SpellInfo.BaseInfo.Entry.Spell4SpellTypesIdSpellType, spell.Caster))
            {
                // the second heal is a share of the first one before its crit and can only restore what the first one left
                float multiHitHeal = heal * GetRatingPercentMod(Property.RatingMultiHitAmount, spell.Caster);

                IDamageDescription multiHit = damageDescriptionFactory.Resolve();
                if (entry.EffectType == SpellEffectType.HealShields)
                    missingShield -= damageDescription.AdjustedDamage;
                else
                {
                    missingHealth -= damageDescription.AdjustedDamage;
                    missingShield -= damageDescription.HealToShieldAmount;
                }

                CalculateHealHit(multiHit, multiHitHeal, missingHealth, missingShield, spell, target, entry);
                damageDescription.MultiHit = multiHit;
            }

            executorContext.SetDamage(damageDescription);
        }

        /// <summary>
        /// Apply crit, the healing multiplier of the target and variance to a heal and store the result in the supplied <see cref="IDamageDescription"/>.
        /// </summary>
        private void CalculateHealHit(IDamageDescription description, float heal, uint missingHealth, uint missingShield, ISpell spell, IUnitEntity target, Spell4EffectsEntry entry)
        {
            // The client expects this damage type for the result of a heal, not Heal or HealShields.
            description.DamageType   = DamageType.Physical;
            description.CombatResult = CombatResult.Hit;

            Spell4HitResultFlags hitResultFlags = spell.Parameters.SpellInfo.BaseInfo.HitResult?.Flags ?? Spell4HitResultFlags.None;
            if (IsCrit(hitResultFlags, spell.Caster))
            {
                description.CombatResult = CombatResult.Critical;
                heal *= GetRatingPercentMod(Property.RatingCritSeverityIncrease, spell.Caster);
            }

            description.RawDamage = (uint)MathF.Max(1f, heal);

            float amount = description.RawDamage * target.GetPropertyValue(Property.HealingMultiplierIncoming);
            if ((entry.Flags & SpellEffectFlags.NoVariance) == 0)
                amount *= 0.95f + Random.Shared.NextSingle() * 0.1f;

            // TODO: healing absorption
            uint total = (uint)MathF.Max(0f, amount);
            if (entry.EffectType == SpellEffectType.HealShields)
                description.AdjustedDamage = Math.Min(total, missingShield);
            else
            {
                // The converted part is taken out of the heal, what does not fit into the shield stays a normal heal.
                float healToShield = Math.Clamp(target.GetPropertyValue(Property.HealToShieldConversion), 0f, 1f);
                description.HealToShieldAmount = Math.Min((uint)(total * healToShield), missingShield);
                description.AdjustedDamage     = Math.Min(total - description.HealToShieldAmount, missingHealth);
            }

            description.OverhealAmount = total - description.AdjustedDamage - description.HealToShieldAmount;
        }

        /// <summary>
        /// Apply armor, crit, glance and shield to the raw damage of a hit and store the result in the supplied <see cref="IDamageDescription"/>.
        /// </summary>
        private void CalculateHit(IDamageDescription description, uint damage, Spell4HitResultFlags hitResultFlags, IUnitEntity caster, IUnitEntity victim, uint availableShield)
        {
            damage = GetDamageAfterArmorMitigation(victim, description.DamageType, damage);

            // TODO: Add in other attacking modifiers like Armor Pierce, Strikethrough, etc.

            if (CalculateCrit(ref damage, hitResultFlags, caster, victim))
                description.CombatResult = CombatResult.Critical;

            uint preGlanceDamage = damage;
            if (CalculateGlance(ref damage, caster, victim))
            {
                uint glanceDamage = preGlanceDamage - damage;
                // TODO: Add CombatLog
            }

            uint shieldedAmount = CalculateShieldAmount(damage, victim, availableShield);
            if (shieldedAmount > damage)
            {
                description.ShieldAbsorbAmount = damage;
                damage = 0;
            }
            else
            {
                description.ShieldAbsorbAmount = shieldedAmount;
                damage -= shieldedAmount;
            }

            // TODO: Add in other defensive modifiers

            description.AdjustedDamage = damage;
        }

        /// <summary>
        /// Returns whether a hit of a spell of the supplied <see cref="SpellType"/> rolls a second hit.
        /// </summary>
        private bool CalculateMultiHit(SpellType spellType, IUnitEntity caster)
        {
            switch (spellType)
            {
                case SpellType.ClassAbility:
                case SpellType.ClassAMP:
                case SpellType.EconConsumable:
                case SpellType.PathGeneral:
                case SpellType.CombatMomentumBuff:
                // most creature spells multi-hit, a few never do
                case SpellType.Creature:
                    break;
                default:
                    return false;
            }

            float multiHitChance = GetRatingPercentMod(Property.RatingMultiHitChance, caster);
            return multiHitChance > 0f && IsSuccessfulChance(multiHitChance);
        }

        /// <summary>
        /// Returns the raw damage of the second hit of a multi-hit.
        /// </summary>
        /// <remarks>
        /// The second hit is a share of the raw damage of the first hit, before its crit, and rolls its own variance.
        /// It keeps the Tenacity bonus of the first hit; that the health lost to the first hit does not raise it is an assumption.
        /// </remarks>
        private uint CalculateMultiHitDamage(uint damage, Spell4EffectsEntry entry, IUnitEntity caster)
        {
            float multiHitDamage = damage * GetRatingPercentMod(Property.RatingMultiHitAmount, caster);
            if ((entry.Flags & SpellEffectFlags.NoVariance) == 0)
                multiHitDamage *= 0.95f + Random.Shared.NextSingle() * 0.1f;

            return (uint)MathF.Max(1f, multiHitDamage);
        }

        /// <summary>
        /// Returns the damage or heal of a <see cref="Spell4EffectsEntry"/> before any multiplier of the caster or target.
        /// </summary>
        private float CalculateBaseAmount(IUnitEntity caster, IUnitEntity target, Spell4EffectsEntry entry, IItemInfo item)
        {
            float basePropertyDamage = CalculateBasePropertyDamage(caster, entry);
            float baseEntityDamage   = CalculateBaseEntityDamage(caster, target, entry, item);

            float typeMultiplier = 1f;
            float typeBaseDamage = 0;
            switch (entry.EffectType)
            {
                case SpellEffectType.Transference:
                {
                    typeMultiplier = BitConverter.UInt32BitsToSingle(entry.DataBits02);
                    typeBaseDamage = entry.DataBits03;
                    break;
                }
                case SpellEffectType.Damage:
                case SpellEffectType.Heal:
                case SpellEffectType.DistanceDependentDamage:
                case SpellEffectType.DistributedDamage:
                case SpellEffectType.HealShields:
                case SpellEffectType.DamageShields:
                {
                    typeMultiplier = BitConverter.UInt32BitsToSingle(entry.DataBits00);
                    typeBaseDamage = entry.DataBits01;
                    break;
                }
            }

            if (caster.Type is not EntityType.Player and not EntityType.Ghost)
            {
                // TODO: some client code specific to non player entities
            }

            return (basePropertyDamage + typeBaseDamage + baseEntityDamage) * typeMultiplier;
        }

        /// <summary>
        /// Get base damage value for the given <see cref="IUnitEntity"/> with the provided parameter data from the <see cref="Spell4EffectsEntry"/>.
        /// </summary>
        private uint CalculateBaseDamage(IUnitEntity caster, IUnitEntity target, Spell4EffectsEntry entry, SpellSchool school, IItemInfo item)
        {
            float baseDamage = CalculateBaseAmount(caster, target, entry, item);

            float propertyMultiplier = caster.GetProperty((Property)(entry.DamageType + 140)).Value;

            // Schools other than spell, melee and ranged have no known multiplier.
            float schoolMultiplier = school switch
            {
                SpellSchool.Spell  => caster.GetPropertyValue(Property.DamageDealtMultiplierSpell),
                SpellSchool.Melee  => caster.GetPropertyValue(Property.DamageDealtMultiplierMelee),
                SpellSchool.Ranged => caster.GetPropertyValue(Property.DamageDealtMultiplierRanged),
                _                  => 1f
            };

            // Vigor scales with the caster's current share of health, Tenacity with the missing share of the target's health.
            // That both multiply the damage type and school multipliers instead of adding to them is an assumption.
            float casterHealthShare  = caster.MaxHealth > 0u ? (float)caster.Health / caster.MaxHealth : 0f;
            float targetHealthShare  = target.MaxHealth > 0u ? (float)target.Health / target.MaxHealth : 1f;
            float vigorMultiplier    = 1f + GetVigor(caster) * casterHealthShare;
            float tenacityMultiplier = 1f + GetRatingPercentMod(Property.RatingTenacity, caster) * (1f - targetHealthShare);

            float damage = propertyMultiplier * schoolMultiplier * baseDamage * vigorMultiplier * tenacityMultiplier;

            if ((entry.Flags & SpellEffectFlags.NoVariance) == 0)
                damage *= 0.95f + Random.Shared.NextSingle() * 0.1f;

            // A hit deals at least 1, also for effects whose multiplier is 0.
            return (uint)MathF.Max(1f, damage);
        }

        /// <summary>
        /// Returns the Vigor bonus of the <see cref="IUnitEntity"/> at full health.
        /// </summary>
        /// <remarks>
        /// The Vigor rating curve starts at 100 percent, which is not part of the bonus.
        /// </remarks>
        private float GetVigor(IUnitEntity entity)
        {
            return GetRatingPercentMod(Property.RatingVigor, entity) - 1f;
        }

        private float CalculateBasePropertyDamage(IUnitEntity caster, Spell4EffectsEntry entry)
        {
            float GetProperty(Property property)
            {
                return caster.GetProperty(property)?.Value ?? 0f;
            }

            GameFormulaEntry forumulaEntry = gameTableManager.GameFormula.GetEntry(1266);

            float value = 0f;
            for (int i = 0; i < 4; i++)
            {
                float intermediateValue = 0f;
                switch (entry.ParameterType[i])
                {
                    case SpellEffectParameterType.Brutality:
                        intermediateValue = GetProperty(Property.Strength);
                        break;
                    case SpellEffectParameterType.Finesse:
                        intermediateValue = GetProperty(Property.Dexterity);
                        break;
                    case SpellEffectParameterType.Tech:
                        intermediateValue = GetProperty(Property.Technology);
                        break;
                    case SpellEffectParameterType.Moxie:
                        intermediateValue = GetProperty(Property.Magic);
                        break;
                    case SpellEffectParameterType.Insight:
                        intermediateValue = GetProperty(Property.Wisdom);
                        break;
                    case SpellEffectParameterType.Grit:
                        intermediateValue = GetProperty(Property.Stamina);
                        break;
                    // client defaults to a value of 0.25f if the game table entry is missing
                    case SpellEffectParameterType.AssaultPower:
                        intermediateValue = GetProperty(Property.AssaultRating) * forumulaEntry?.Datafloat0 ?? 0.25f;
                        break;
                    case SpellEffectParameterType.SupportPower:
                        intermediateValue = GetProperty(Property.SupportRating) * forumulaEntry?.Datafloat01 ?? 0.25f;
                        break;
                }

                value += intermediateValue * entry.ParameterValue[i];
            }

            return MathF.Round(value, MidpointRounding.AwayFromZero);
        }

        private float CalculateBaseEntityDamage(IUnitEntity caster, IUnitEntity target, Spell4EffectsEntry entry, IItemInfo item)
        {
            float value = 0f;
            for (int i = 0; i < 4; i++)
            {
                float intermediateValue = 0f;
                switch (entry.ParameterType[i])
                {
                    case SpellEffectParameterType.TargetMaxHealth:
                        intermediateValue = target.MaxHealth;
                        break;
                    case SpellEffectParameterType.CasterMaxHealth:
                        intermediateValue = caster.MaxHealth;
                        break;
                    case SpellEffectParameterType.CasterShieldCapacity:
                        intermediateValue = caster.Shield;
                        break;
                    case SpellEffectParameterType.TargetShieldCapacity:
                        intermediateValue = target.Shield;
                        break;
                    case SpellEffectParameterType.CasterMaxShieldCapacity:
                        intermediateValue = caster.MaxShieldCapacity;
                        break;
                    case SpellEffectParameterType.TargetMaxShieldCapacity:
                        intermediateValue = target.MaxShieldCapacity;
                        break;
                    case SpellEffectParameterType.ItemBudget:
                        if (item == null)
                            log.LogWarning($"Spell effect {entry.Id} scales with an item but spell {entry.SpellId} was not cast from one!");

                        intermediateValue = item?.SpellBudget ?? 0f;
                        break;
                    case SpellEffectParameterType.TargetCurrentHealth:
                        intermediateValue = target.Health;
                        break;
                    case SpellEffectParameterType.TargetMissingHealth:
                        intermediateValue = (target.MaxHealth - target.Health);
                        break;
                    case SpellEffectParameterType.TargetMissingShields:
                        intermediateValue = (target.MaxShieldCapacity - target.Shield);
                        break;
                    case SpellEffectParameterType.CasterCurrentHealth:
                        intermediateValue = caster.Health;
                        break;
                    case SpellEffectParameterType.CasterMissingHealth:
                        intermediateValue = (caster.MaxHealth - caster.Health);
                        break;
                    case SpellEffectParameterType.CasterMissingShields:
                        intermediateValue = (caster.MaxShieldCapacity - caster.Shield);
                        break;
                    case SpellEffectParameterType.PerLevel:
                        intermediateValue = caster.Level;
                        break;
                }

                value += intermediateValue * entry.ParameterValue[i];
            }

            return value;
        }

        private uint GetDamageAfterArmorMitigation(IUnitEntity victim, DamageType damageType, uint damage)
        {
            GameFormulaEntry armorFormulaEntry = gameTableManager.GameFormula.GetEntry(1234);
            float maximumArmorMitigation = (float)(armorFormulaEntry.Dataint01 * 0.01);
            float mitigationPct = (armorFormulaEntry.Datafloat0 / victim.Level * armorFormulaEntry.Datafloat01) * victim.GetPropertyValue(Property.Armor) / 100;

            if (damageType == DamageType.Physical)
                mitigationPct += victim.GetPropertyValue(Property.DamageMitigationPctOffsetMagic);
            else if (damageType == DamageType.Tech)
                mitigationPct += victim.GetPropertyValue(Property.DamageMitigationPctOffsetTech);
            else if (damageType == DamageType.Magic)
                mitigationPct += victim.GetPropertyValue(Property.DamageMitigationPctOffsetMagic);

            if (mitigationPct > 0f)
                damage = (uint)Math.Round(damage * (1f - Math.Clamp(mitigationPct, 0f, maximumArmorMitigation)));

            return damage;
        }

        private bool IsSuccessfulChance(float percentage)
        {
            return new Random().Next(1, 10000) <= percentage * 10000f;
        }

        /// <summary>
        /// Calculates and returns the shielded amount of damage.
        /// </summary>
        private uint CalculateShieldAmount(uint damage, IUnitEntity victim, uint availableShield)
        {
            uint maxShieldAmount = (uint)(damage * victim.GetPropertyValue(Property.ShieldMitigationMax));
            uint shieldedAmount = Math.Min(availableShield, maxShieldAmount);

            return shieldedAmount;
        }

        /// <summary>
        /// Returns whether this attack was deflected.
        /// </summary>
        /// <remarks>Calculates chance to deflect an attack, avoiding all damage from that attack.</remarks>
        private bool CalculateDeflect(Spell4HitResultFlags hitResultFlags, IUnitEntity attacker, IUnitEntity victim)
        {
            if ((hitResultFlags & (Spell4HitResultFlags.NoDeflect | Spell4HitResultFlags.AlwaysCritNoDeflect | Spell4HitResultFlags.NoCritOrDeflect)) != 0)
                return false;

            // TODO: Add in Strikethrough Calculations (and that increases Armor Pierce)

            float deflectChance = GetRatingPercentMod(Property.RatingAvoidIncrease, victim);
            return IsSuccessfulChance(deflectChance);
        }

        /// <summary>
        /// Returns whether this attack crit, and if so, modifies the referenced damage value appropriately.
        /// </summary>
        private bool CalculateCrit(ref uint damage, Spell4HitResultFlags hitResultFlags, IUnitEntity attacker, IUnitEntity victim)
        {
            // TODO: Add in Crit Deflect and Critical Mitigation calculations

            bool crit = IsCrit(hitResultFlags, attacker);
            if (crit)
                damage = (uint)Math.Round(damage * GetRatingPercentMod(Property.RatingCritSeverityIncrease, attacker));

            return crit;
        }

        /// <summary>
        /// Returns whether a damage or heal result of the <see cref="IUnitEntity"/> is a crit.
        /// </summary>
        private bool IsCrit(Spell4HitResultFlags hitResultFlags, IUnitEntity caster)
        {
            if ((hitResultFlags & (Spell4HitResultFlags.NoCrit | Spell4HitResultFlags.NoCritOrDeflect)) != 0)
                return false;

            if ((hitResultFlags & Spell4HitResultFlags.AlwaysCritNoDeflect) != 0)
                return true;

            float critRate = GetRatingPercentMod(Property.RatingCritChanceIncrease, caster);
            return critRate > 0f && IsSuccessfulChance(critRate);
        }

        /// <summary>
        /// Returns whether this attack was glanced, and if so, modifies the referenced damage value appropriately.
        /// </summary>
        private bool CalculateGlance(ref uint damage, IUnitEntity attacker, IUnitEntity victim)
        {
            float glanceChance = GetRatingPercentMod(Property.RatingGlanceChance, victim);
            if (glanceChance <= 0f)
                return false;

            bool glance = IsSuccessfulChance(glanceChance);
            if (glance)
                damage = (uint)Math.Round((float)(damage * (1 - GetRatingPercentMod(Property.RatingGlanceAmount, victim))));

            return glance;
        }

        /// <summary>
        /// Returns the total of a rating <see cref="Property"/> and its base property for <see cref="IUnitEntity"/>, as a fraction.
        /// </summary>
        public float GetRatingPercentMod(Property property, IUnitEntity entity)
        {
            GameFormulaEntry gameFormula = null;
            // TODO: Check if all properties have the same formula applied to them
            switch (property)
            {
                case Property.Armor:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1234);
                    break;
                case Property.RatingArmorPierce:
                case Property.IgnoreArmorBase:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1269);
                    break;
                case Property.RatingAvoidReduce: // Strikethrough
                case Property.BaseAvoidReduceChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1230);
                    break;
                case Property.RatingAvoidIncrease: // Deflect
                case Property.BaseAvoidChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1235);
                    break;
                case Property.RatingCriticalMitigation:
                case Property.BaseCriticalMitigation:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1236);
                    break;
                case Property.RatingCritChanceDecrease: // Deflect Crit Chance
                case Property.BaseAvoidCritChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1236);
                    break;
                case Property.RatingCritChanceIncrease:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1231);
                    break;
                case Property.RatingCritSeverityIncrease:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1232);
                    break;
                case Property.CCDurationModifier:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1274);
                    break;
                case Property.RatingDamageReflectAmount:
                case Property.BaseDamageReflectAmount:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1272);
                    break;
                case Property.RatingDamageReflectChance:
                case Property.BaseDamageReflectChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1241);
                    break;
                case Property.RatingFocusRecovery:
                case Property.BaseFocusRecoveryInCombat:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1237);
                    break;
                case Property.RatingGlanceAmount:
                case Property.BaseGlanceAmount:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1271);
                    break;
                case Property.RatingGlanceChance:
                case Property.BaseGlanceChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1245);
                    break;
                case Property.RatingIntensity:
                case Property.BaseIntensity:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1243);
                    break;
                case Property.RatingHope:
                case Property.BaseHope:
                    gameFormula = gameTableManager.GameFormula.GetEntry(2379);
                    break;
                case Property.RatingLifesteal:
                case Property.BaseLifesteal:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1233);
                    break;
                case Property.RatingMultiHitAmount:
                case Property.BaseMultiHitAmount:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1270);
                    break;
                case Property.RatingMultiHitChance:
                case Property.BaseMultiHitChance:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1240);
                    break;
                case Property.RatingTenacity:
                case Property.BaseTenacity:
                    gameFormula = gameTableManager.GameFormula.GetEntry(2378);
                    break;
                case Property.RatingVigor:
                case Property.BaseVigor:
                    gameFormula = gameTableManager.GameFormula.GetEntry(1244);
                    break;
                default:
                    log.LogWarning($"Unhandled Property in calculating Percentage from Rating: {property}");
                    break;
            }

            // Rating curve of the client: linear up to the point where it reaches Datafloat02,
            // then a cosine soft cap that flattens with Datafloat03. The curve is in percent.
            float rating = entity.GetPropertyValue(property);
            float slope  = gameFormula.Datafloat0 / entity.Level * gameFormula.Datafloat01;
            float knee   = (gameFormula.Datafloat02 - gameFormula.Dataint0) / slope;

            float ratingPercent;
            if (rating < knee)
                ratingPercent = slope * rating + gameFormula.Dataint0;
            else
            {
                float overKnee = rating - knee;
                ratingPercent = MathF.Cos(overKnee / (overKnee + gameFormula.Datafloat03) * MathF.PI / 2f) * overKnee * slope + gameFormula.Datafloat02;
            }

            // Return a decimal representing the % applied by this rating.
            return Math.Min(GetBasePercentMod(property, entity) + ratingPercent / 100f, gameFormula.Dataint01 / 100f);
        }

        private float GetBasePercentMod(Property property, IUnitEntity entity)
        {
            float baseValue = 0f;
            switch (property)
            {
                case Property.RatingArmorPierce:
                case Property.IgnoreArmorBase:
                    baseValue = entity.GetPropertyValue(Property.IgnoreArmorBase);
                    break;
                case Property.RatingAvoidReduce: // Strikethrough
                case Property.BaseAvoidReduceChance:
                    baseValue = entity.GetPropertyValue(Property.BaseAvoidReduceChance);
                    break;
                case Property.RatingAvoidIncrease: // Deflect
                case Property.BaseAvoidChance:
                    baseValue = entity.GetPropertyValue(Property.BaseAvoidChance);
                    break;
                case Property.RatingCriticalMitigation:
                case Property.BaseCriticalMitigation:
                    baseValue = entity.GetPropertyValue(Property.BaseCriticalMitigation);
                    break;
                case Property.RatingCritChanceDecrease: // Deflect Crit Chance
                case Property.BaseAvoidCritChance:
                    baseValue = entity.GetPropertyValue(Property.BaseAvoidCritChance);
                    break;
                case Property.RatingCritChanceIncrease:
                case Property.BaseCritChance:
                    baseValue = entity.GetPropertyValue(Property.BaseCritChance);
                    break;
                case Property.RatingCritSeverityIncrease:
                case Property.CriticalHitSeverityMultiplier:
                    baseValue = entity.GetPropertyValue(Property.CriticalHitSeverityMultiplier);
                    break;
                case Property.RatingDamageReflectAmount:
                case Property.BaseDamageReflectAmount:
                    baseValue = entity.GetPropertyValue(Property.BaseDamageReflectAmount);
                    break;
                case Property.RatingDamageReflectChance:
                case Property.BaseDamageReflectChance:
                    baseValue = entity.GetPropertyValue(Property.BaseDamageReflectChance);
                    break;
                case Property.RatingFocusRecovery:
                case Property.BaseFocusRecoveryInCombat:
                    baseValue = entity.GetPropertyValue(Property.BaseFocusRecoveryInCombat);
                    break;
                case Property.RatingGlanceAmount:
                case Property.BaseGlanceAmount:
                    baseValue = entity.GetPropertyValue(Property.BaseGlanceAmount);
                    break;
                case Property.RatingGlanceChance:
                case Property.BaseGlanceChance:
                    baseValue = entity.GetPropertyValue(Property.BaseGlanceChance);
                    break;
                case Property.RatingIntensity:
                case Property.BaseIntensity:
                    baseValue = entity.GetPropertyValue(Property.BaseIntensity);
                    break;
                case Property.RatingHope:
                case Property.BaseHope:
                    baseValue = entity.GetPropertyValue(Property.BaseHope);
                    break;
                case Property.RatingLifesteal:
                case Property.BaseLifesteal:
                    baseValue = entity.GetPropertyValue(Property.BaseLifesteal);
                    break;
                case Property.RatingMultiHitAmount:
                case Property.BaseMultiHitAmount:
                    baseValue = entity.GetPropertyValue(Property.BaseMultiHitAmount);
                    break;
                case Property.RatingMultiHitChance:
                case Property.BaseMultiHitChance:
                    baseValue = entity.GetPropertyValue(Property.BaseMultiHitChance);
                    break;
                case Property.RatingTenacity:
                case Property.BaseTenacity:
                    baseValue = entity.GetPropertyValue(Property.BaseTenacity);
                    break;
                case Property.RatingVigor:
                case Property.BaseVigor:
                    baseValue = entity.GetPropertyValue(Property.BaseVigor);
                    break;
                default:
                    log.LogWarning($"Unhandled Property in calculating Percentage from Base: {property}");
                    break;
            }

            return baseValue;
        }
    }
}
