using System;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Clé de rôle du niveau : un rôle de position, avec ou sans la couche IGL (ADR-042). Un IGL garde une position : son
    /// rôle principal s'il n'est pas IGL, sinon son premier rôle secondaire qui ne l'est pas, sinon la position par défaut
    /// du modèle.
    /// </summary>
    public readonly struct RoleKey : IEquatable<RoleKey>
    {
        public RoleKey(PlayerRole position, bool isIgl)
        {
            Position = position;
            IsIgl = isIgl;
        }

        public PlayerRole Position { get; }
        public bool IsIgl { get; }

        /// <summary>Clé d'un profil ; profil absent ou sans rôle : position par défaut du modèle, sans couche IGL.</summary>
        public static RoleKey From(PlayerProfile profile, RatingModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (model.Igl == null) throw new ArgumentException("Modèle de niveau sans couche igl.", nameof(model));
            return From(profile, model.Igl.DefaultPosition);
        }

        internal static RoleKey From(PlayerProfile profile, PlayerRole defaultPosition)
        {
            var roles = profile?.Roles;
            if (roles == null || roles.Count == 0) return new RoleKey(defaultPosition, false);

            bool igl = false;
            RoleAssignment primary = null;
            foreach (var role in roles)
            {
                if (role == null) continue;
                if (role.Role == PlayerRole.InGameLeader) igl = true;
                if (role.Primary && primary == null) primary = role;
            }

            if (primary != null && RatingModel.IsPosition(primary.Role)) return new RoleKey(primary.Role, igl);
            foreach (var role in roles)
            {
                if (role != null && !role.Primary && RatingModel.IsPosition(role.Role)) return new RoleKey(role.Role, igl);
            }

            return new RoleKey(defaultPosition, igl);
        }

        public bool Equals(RoleKey other) => Position == other.Position && IsIgl == other.IsIgl;

        public override bool Equals(object obj) => obj is RoleKey other && Equals(other);

        public override int GetHashCode() => ((int)Position * 2) + (IsIgl ? 1 : 0);

        public static bool operator ==(RoleKey left, RoleKey right) => left.Equals(right);

        public static bool operator !=(RoleKey left, RoleKey right) => !left.Equals(right);

        /// <summary>« Sniper » ou « Sniper+IGL » : pour le journal et les messages de test.</summary>
        public override string ToString() => IsIgl ? Position + "+IGL" : Position.ToString();
    }
}
