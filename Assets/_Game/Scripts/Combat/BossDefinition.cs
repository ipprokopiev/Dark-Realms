using System;
using UnityEngine;

namespace DarkRealms
{
    public enum BossShape { AroundCaster, AtTarget, Lane }

    [Serializable]
    public struct BossMove
    {
        public string Name;
        public BossShape Shape;
        public float Reach, Size, Windup, Recovery;
        public int Damage;

        public BossMove(string name, BossShape shape, float reach, float size, float windup, float recovery, int damage)
        {
            Name = name;
            Shape = shape;
            Reach = reach;
            Size = size;
            Windup = windup;
            Recovery = recovery;
            Damage = damage;
        }

        public bool Contains(Vector3 origin, Vector3 direction, Vector3 point)
        {
            if (Shape != BossShape.Lane)
                return CombatTargeting.InRange(origin, point, Size);
            Vector3 offset = point - origin;
            offset.y = 0f;
            float depth = Vector3.Dot(direction, offset);
            float across = Vector3.Dot(Vector3.Cross(Vector3.up, direction), offset);
            return depth >= 0f && depth <= Reach && Mathf.Abs(across) <= Size;
        }
    }

    [CreateAssetMenu(menuName = "Dark Realms/Boss Encounter")]
    public sealed class BossDefinition : ScriptableObject
    {
        [SerializeField] private string title;
        [SerializeField] private string firstPhase, finalPhase;
        [SerializeField, Range(.1f, .9f)] private float threshold = .5f;
        [SerializeField] private BossMove[] opening, desperate;
        public string Title => title;
        public string PhaseName(int phase) => phase == 1 ? firstPhase : finalPhase;
        public float Threshold => threshold;
        public BossMove[] Moves(int phase) => phase == 1 ? opening : desperate;

        public void Configure(string label, string first, string last, float phaseThreshold, BossMove[] initial, BossMove[] final)
        {
            title = label;
            firstPhase = first;
            finalPhase = last;
            threshold = phaseThreshold;
            opening = initial;
            desperate = final;
        }
    }
}
