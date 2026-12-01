using System.Numerics;
using NexusForever.Game.Abstract.Map;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Entity
{
    /// <summary>
    /// An <see cref="IGridEntity"/> is en entity that is part of an <see cref="IMap"/> grid.
    /// </summary>
    public interface IGridEntity : IDisposable, IUpdate
    {
        uint Guid { get; }
        IBaseMap Map { get; }
        Vector3 Position { get; }

        IMapInfo PreviousMap { get; }

        /// <summary>
        /// Determines if the <see cref="IGridEntity"/> is on a <see cref="IBaseMap"/>.
        /// </summary>
        bool InWorld { get; }

        /// <summary>
        /// Determines if the <see cref="IGridEntity"/> is pending removal from the <see cref="IBaseMap"/>.
        /// </summary>
        bool PendingRemoval { get; }

        /// <summary>
        /// Distance between <see cref="IGridEntity"/> and a <see cref="IMapGrid"/> for activation.
        /// </summary>
        float ActivationRange { get; }

        float? RangeCheck { get; }

        /// <summary>
        /// Run <see cref="Action"/> on the entity in a thread-safe manner on the world thread.
        /// </summary>
        /// <param name="action">Action to run on the world thread.</param>
        Task SynchroniseAsync(Action action);

        /// <summary>
        /// Run <see cref="Func{T}"/> on the entity in a thread-safe manner on the world thread.
        /// </summary>
        /// <param name="func">Function to run on the world thread.</param>
        Task<T> SynchroniseAsync<T>(Func<T> func);

        /// <summary>
        /// Initialise <see cref="IGridEntity"/>
        /// </summary>
        void Initialise();

        /// <summary>
        /// Invoke <see cref="Action{T}"/> against <see cref="IGridEntity"/> script collection.
        /// </summary>
        void InvokeScriptCollection<T>(Action<T> action);

        /// <summary>
        /// Invoke <see cref="Func{TIn, TOut}"/> against <see cref="IGridEntity"/> script collection.
        /// </summary>
        TOut? InvokeScriptCollection<TOut, TIn>(Func<TIn, TOut> func) where TOut : struct;

        /// <summary>
        /// Enqueue <see cref="IGridEntity"/> for addition to the <see cref="IBaseMap"/>.
        /// </summary>
        void AddToMap(IBaseMap map, Vector3 position, OnAddDelegate callback = null);

        /// <summary>
        /// Enqueue <see cref="IGridEntity"/> for removal from the <see cref="IBaseMap"/>.
        /// </summary>
        void RemoveFromMap(OnRemoveDelegate callback = null);

        /// <summary>
        /// Enqueue <see cref="IGridEntity"/> for relocation on the <see cref="IBaseMap"/>.
        /// </summary>
        void RelocateOnMap(Vector3 position, OnRelocateDelegate callback = null);

        /// <summary>
        /// Enqueue <see cref="IGridEntity"/> for visibility update on the <see cref="IBaseMap"/>.
        /// </summary>
        void VisibilityUpdate();

        /// <summary>
        /// Add <see cref="IBaseMap"/>, guid and position information to <see cref="IGridEntity"/>.
        /// </summary>
        void SetMap(IBaseMap map, uint guid, Vector3 vector);

        /// <summary>
        /// Clear existing <see cref="IBaseMap"/>, guid and position information from <see cref="IGridEntity"/>.
        /// </summary>
        void ClearMap();

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is enqueued to be added to <see cref="IBaseMap"/>.
        /// </summary>
        void OnEnqueueAddToMap();

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is enqueued to be removed from <see cref="IBaseMap"/>.
        /// </summary>
        void OnEnqueueRemoveFromMap();

        void AddVisionEntity(IGridEntity entity);

        void RemoveVisionEntity(IGridEntity entity);

        /// <summary>
        /// Return visible <see cref="IGridEntity"/> by supplied guid.
        /// </summary>
        T GetVisible<T>(uint guid) where T : IGridEntity;

        IEnumerable<IGridEntity> GetVisible();

        /// <summary>
        /// Return visible <see cref="IWorldEntity"/> by supplied creature id.
        /// </summary>
        IEnumerable<T> GetVisibleCreature<T>(uint creatureId) where T : IWorldEntity;

        /// <summary>
        /// Return visible <see cref="IPlayer"/> by supplied identity.
        /// </summary>
        IPlayer GetVisiblePlayer(Identity identity);

        /// <summary>
        /// Set range check for <see cref="IGridEntity"/>.
        /// </summary>
        void SetInRangeCheck(float range);

        /// <summary>
        /// Checks if the provided <see cref="IGridEntity"/> is at a range to trigger an event on this <see cref="IGridEntity"/>.
        /// </summary>
        void CheckEntityInRange(IGridEntity target);

        /// <summary>
        /// Returns all <see cref="IGridEntity"/> in range of this <see cref="IGridEntity"/>.
        /// </summary>
        IEnumerable<T> GetInRange<T>(uint guid) where T : IGridEntity;
    }
}