using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Static.Entity;

namespace NexusForever.Game.Entity
{
    public class StatValue : IStatValue
    {
        [Flags]
        public enum StatSaveMask
        {
            None   = 0x00,
            Create = 0x01,
            Value  = 0x02,
            Data   = 0x04
        }

        public Static.Entity.Stat Stat { get; }
        public StatType Type { get; }

        public float Value
        {
            get => value;
            set
            {
                this.value = value;
                saveMask |= StatSaveMask.Value;
            }
        }

        private float value;

        public uint Data
        {
            get;
            set
            {
                field = value;
                saveMask |= StatSaveMask.Data;
            }
        }

        private StatSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IStatValue"/> from an existing database model.
        /// </summary>
        public StatValue(CharacterStatModel model)
        {
            Stat  = (Static.Entity.Stat)model.Stat;
            Type  = EntityManager.Instance.GetStatAttribute(Stat).Type;
            Value = model.Value;
            Data  = model.Data;
        }

        /// <summary>
        /// Create a new <see cref="IStatValue"/> from an existing database model.
        /// </summary>
        public StatValue(EntityStatModel model)
        {
            Stat  = (Static.Entity.Stat)model.Stat;
            Type  = EntityManager.Instance.GetStatAttribute(Stat).Type;
            Value = model.Value;
        }

        /// <summary>
        /// Create a new <see cref="IStatValue"/> from an existing entity template.
        /// </summary>
        public StatValue(ICreatureInfoStat template)
        {
            Stat  = template.Stat;
            Type  = EntityManager.Instance.GetStatAttribute(Stat).Type;
            Value = template.Value;
        }

        /// <summary>
        /// Create a new <see cref="IStatValue"/> from supplied <see cref="Stat"/> and value.
        /// </summary>
        public StatValue(Static.Entity.Stat stat, uint value)
        {
            Stat     = stat;
            Type     = StatType.Integer;
            Value    = value;
            saveMask = StatSaveMask.Create;
        }

        /// <summary>
        /// Create a new <see cref="IStatValue"/> from supplied <see cref="Stat"/> and value.
        /// </summary>
        public StatValue(Static.Entity.Stat stat, float value)
        {
            Stat     = stat;
            Type     = StatType.Float;
            Value    = value;
            saveMask = StatSaveMask.Create;
        }

        public StatValue(Static.Entity.Stat stat, uint value, uint data)
        {
            Stat     = stat;
            Type     = StatType.Data;
            Value    = value;
            Data     = data;
            saveMask = StatSaveMask.Create;
        }

        public void SaveCharacter(ulong characterId, CharacterContext context)
        {
            if (saveMask == StatSaveMask.None)
                return;

            if ((saveMask & StatSaveMask.Create) != 0)
            {
                context.Add(new CharacterStatModel
                {
                    Id    = characterId,
                    Stat  = (byte)Stat,
                    Value = Value
                });
            }
            else
            {
                var statModel = new CharacterStatModel
                {
                    Id   = characterId,
                    Stat = (byte)Stat
                };

                EntityEntry<CharacterStatModel> statEntity = context.Attach(statModel);
                if ((saveMask & StatSaveMask.Value) != 0)
                {
                    statModel.Value = Value;
                    statEntity.Property(p => p.Value).IsModified = true;
                }

                if ((saveMask & StatSaveMask.Data) != 0)
                {
                    statModel.Data = Data;
                    statEntity.Property(p => p.Data).IsModified = true;
                }
            }

            saveMask = StatSaveMask.None;
        }

        /*public void SaveEntity(CharacterContext context)
        {
        }*/
    }
}
