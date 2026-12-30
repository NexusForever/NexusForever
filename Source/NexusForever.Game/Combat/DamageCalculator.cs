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
            IUnitEntity caster        = executorContext.SpellExecutorContext.Spell.Caster;
            Spell4EffectsEntry entry  = executorContext.SpellTargetEffectInfo.Entry;
            Spell4BaseEntry spellBase = executorContext.SpellExecutorContext.Spell.Parameters.SpellInfo.BaseInfo.Entry;

            Spell4HitResultFlags hitResultFlags = executorContext.SpellExecutorContext.Spell.Parameters.SpellInfo.BaseInfo.HitResult?.Flags ?? Spell4HitResultFlags.None;

            damageDescription.DamageType   = entry.DamageType;
            damageDescription.CombatResult = executorContext.CombatResult ?? CalculateCombatResult(executorContext.SpellExecutorContext, victim);

            if (damageDescription.CombatResult == CombatResult.Avoid)
                return;

            float baseDamage = CalculateBaseDamage(caster, victim, entry, spellBase.School);
            CalculateHit(damageDescription, baseDamage, entry, caster, victim, victim.Shield);

            if (CalculateMultiHit(entry, caster))
            {
                IDamageDescription multiHit = damageDescriptionFactory.Resolve();
                multiHit.DamageType   = damageDescription.DamageType;
                multiHit.CombatResult = CalculateMultiHitCombatResult(hitResultFlags, caster, victim);

                if (multiHit.CombatResult == CombatResult.Avoid)
                {
                    // An avoided second hit has no raw damage but still deals 1, which the shield can take like any other damage.
                    ApplyDamage(multiHit, 1u, victim, victim.Shield - damageDescription.ShieldAbsorbAmount);
                }
                else
                {
                    // The second hit is a share of the base damage of the first hit.
                    // It keeps the Tenacity bonus of the first hit; that the health lost to the first hit does not raise it is an assumption.
                    float multiHitDamage = baseDamage * GetRatingPercentMod(Property.RatingMultiHitAmount, caster);

                    // Armor, glance and shield act on the second hit the same way as on the first; this is an assumption.
                    // The shield left after the first hit is what the second hit can use.
                    CalculateHit(multiHit, multiHitDamage, entry, caster, victim, victim.Shield - damageDescription.ShieldAbsorbAmount);
                }

                damageDescription.MultiHit = multiHit;
            }

            executorContext.SetDamage(damageDescription);

            // TODO: Queue Proc Events*/
        }

        /// <summary>
        /// Returns the <see cref="CombatResult"/> of a first hit on the supplied <see cref="IUnitEntity"/>.
        /// </summary>
        /// <remarks>
        /// A deflect is added to the combat logs of the supplied <see cref="ISpellExecutorContext"/>.
        /// </remarks>
        public CombatResult CalculateCombatResult(ISpellExecutorContext executorContext, IUnitEntity victim)
        {
            IUnitEntity caster                  = executorContext.Spell.Caster;
            Spell4HitResultFlags hitResultFlags = executorContext.Spell.Parameters.SpellInfo.BaseInfo.HitResult?.Flags ?? Spell4HitResultFlags.None;

            CombatResult combatResult = CalculateCombatResult(hitResultFlags, caster, victim);
            if (combatResult == CombatResult.Avoid)
            {
                executorContext.AddCombatLog(new CombatLogDeflect
                {
                    BMultiHit = false,
                    CastData  = new CombatLogCastData
                    {
                        CasterId     = caster.Guid,
                        TargetId     = victim.Guid,
                        SpellId      = executorContext.Spell.Parameters.SpellInfo.Entry.Id, // TODO: This was updated in order to use ISpell, check if correct
                        CombatResult = combatResult
                    }
                });
            }

            return combatResult;
        }

        /// <summary>
        /// Returns the <see cref="CombatResult"/> of the first hit.
        /// </summary>
        private CombatResult CalculateCombatResult(Spell4HitResultFlags hitResultFlags, IUnitEntity attacker, IUnitEntity victim)
        {
            if ((hitResultFlags & Spell4HitResultFlags.ForceCritical) != 0)
                return CombatResult.Critical;

            if ((hitResultFlags & Spell4HitResultFlags.ForceHit) != 0)
                return CombatResult.Hit;

            if ((hitResultFlags & Spell4HitResultFlags.NoDeflect) == 0 && CalculateDeflect(attacker, victim))
                return CombatResult.Avoid;

            if ((hitResultFlags & Spell4HitResultFlags.NoCrit) == 0 && CalculateCrit(attacker, victim))
                return CombatResult.Critical;

            return CombatResult.Hit;
        }

        /// <summary>
        /// Returns the <see cref="CombatResult"/> of the second hit of a multi-hit.
        /// </summary>
        /// <remarks>
        /// A forced result of the first hit does not carry over, the second hit of such a spell skips the crit roll instead.
        /// </remarks>
        private CombatResult CalculateMultiHitCombatResult(Spell4HitResultFlags hitResultFlags, IUnitEntity attacker, IUnitEntity victim)
        {
            if ((hitResultFlags & Spell4HitResultFlags.NoDeflect) == 0 && CalculateDeflect(attacker, victim))
                return CombatResult.Avoid;

            if ((hitResultFlags & (Spell4HitResultFlags.NoCrit | Spell4HitResultFlags.ForceCritical | Spell4HitResultFlags.ForceHit)) != 0)
                return CombatResult.Hit;

            return CalculateCrit(attacker, victim) ? CombatResult.Critical : CombatResult.Hit;
        }

        /// <summary>
        /// Calculate the damage of a hit from the supplied base damage and store it in the supplied <see cref="IDamageDescription"/>.
        /// </summary>
        /// <remarks>
        /// Raw damage contains the variance and the crit severity, armor, glance and shield are applied after it.
        /// </remarks>
        private void CalculateHit(IDamageDescription description, float baseDamage, Spell4EffectsEntry entry, IUnitEntity caster, IUnitEntity victim, uint availableShield)
        {
            if ((entry.Flags & SpellEffectFlags.NoVariance) == 0)
                baseDamage *= 0.95f + Random.Shared.NextSingle() * 0.1f;

            // TODO: Add in Critical Mitigation calculations
            if (description.CombatResult == CombatResult.Critical)
                baseDamage *= GetRatingPercentMod(Property.RatingCritSeverityIncrease, caster);

            // A hit deals at least 1, also for effects whose multiplier is 0.
            uint damage = (uint)MathF.Max(1f, baseDamage);
            description.RawDamage       = damage;
            description.RawScaledDamage = damage;

            damage = GetDamageAfterArmorMitigation(victim, description.DamageType, damage);

            // TODO: Add in other attacking modifiers like Armor Pierce, Strikethrough, etc.

            uint preGlanceDamage = damage;
            if (CalculateGlance(ref damage, caster, victim))
            {
                description.GlanceAmount = preGlanceDamage - damage;
                // TODO: Add CombatLog
            }

            ApplyDamage(description, damage, victim, availableShield);
        }

        /// <summary>
        /// Split the supplied damage between shield and health and store it in the supplied <see cref="IDamageDescription"/>.
        /// </summary>
        private void ApplyDamage(IDamageDescription description, uint damage, IUnitEntity victim, uint availableShield)
        {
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
        /// Returns whether a hit of the supplied <see cref="Spell4EffectsEntry"/> rolls a second hit.
        /// </summary>
        private bool CalculateMultiHit(Spell4EffectsEntry entry, IUnitEntity caster)
        {
            if ((entry.Flags & SpellEffectFlags.NoMultiHit) != 0)
                return false;

            float multiHitChance = GetRatingPercentMod(Property.RatingMultiHitChance, caster);
            return multiHitChance > 0f && IsSuccessfulChance(multiHitChance);
        }

        /// <summary>
        /// Get base damage value for the given <see cref="IUnitEntity"/> with the provided parameter data from the <see cref="Spell4EffectsEntry"/>.
        /// </summary>
        /// <remarks>
        /// Both hits of a multi-hit share this value, it does not contain the variance.
        /// </remarks>
        private float CalculateBaseDamage(IUnitEntity caster, IUnitEntity target, Spell4EffectsEntry entry, SpellSchool school)
        {
            float basePropertyDamage = CalculateBasePropertyDamage(caster, entry);
            float baseEntityDamage   = CalculateBaseEntityDamage(caster, target, entry);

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

            float baseDamage = (basePropertyDamage + typeBaseDamage + baseEntityDamage) * typeMultiplier;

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

            return propertyMultiplier * schoolMultiplier * baseDamage * vigorMultiplier * tenacityMultiplier;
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

        private float CalculateBaseEntityDamage(IUnitEntity caster, IUnitEntity target, Spell4EffectsEntry entry)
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
                        intermediateValue = entry.ParameterValue[i];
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
        private bool CalculateDeflect(IUnitEntity attacker, IUnitEntity victim)
        {
            // TODO: Add in Strikethrough Calculations (and that increases Armor Pierce)

            float deflectChance = GetRatingPercentMod(Property.RatingAvoidIncrease, victim);
            return IsSuccessfulChance(deflectChance);
        }

        /// <summary>
        /// Returns whether this attack crit.
        /// </summary>
        private bool CalculateCrit(IUnitEntity attacker, IUnitEntity victim)
        {
            // TODO: Add in Crit Deflect calculations

            float critRate = GetRatingPercentMod(Property.RatingCritChanceIncrease, attacker);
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

        private float GetRatingPercentMod(Property property, IUnitEntity entity)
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
            // TODO: Use the effective level once entities have one.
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
