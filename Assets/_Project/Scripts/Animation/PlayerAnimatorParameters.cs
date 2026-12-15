using UnityEngine;

namespace Astra.Animation
{
    /// <summary>
    /// Centralized Animator parameter names and precomputed hashes for 8-state
    /// top-down 2D character locomotion (Idle/Walk x Down/Up/Left/Right).
    /// </summary>
    public static class PlayerAnimatorParameters
    {
        public const string MoveXName = "MoveX";
        public const string MoveYName = "MoveY";
        public const string IsMovingName = "IsMoving";

        public static readonly int MoveX = Animator.StringToHash(MoveXName);
        public static readonly int MoveY = Animator.StringToHash(MoveYName);
        public static readonly int IsMoving = Animator.StringToHash(IsMovingName);
    }
}
