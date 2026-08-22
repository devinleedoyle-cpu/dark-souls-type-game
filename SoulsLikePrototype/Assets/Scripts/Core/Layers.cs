using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Central place for Unity layer names so every script uses the same ones.
    /// The scene builder (Editor/PrototypeSceneBuilder.cs) creates these layers.
    /// If a layer is missing, the mask becomes 0 and hits are simply ignored.
    /// </summary>
    public static class Layers
    {
        public static readonly int PlayerLayer = LayerMask.NameToLayer("Player");
        public static readonly int EnemyLayer  = LayerMask.NameToLayer("Enemy");

        public static int PlayerMask => SafeMask(PlayerLayer);
        public static int EnemyMask   => SafeMask(EnemyLayer);

        public static int SafeMask(int layer)
        {
            return (layer >= 0 && layer < 32) ? 1 << layer : 0;
        }
    }
}