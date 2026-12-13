using UnityEngine;

namespace DarkRealms
{
    public sealed class KaelIdle : MonoBehaviour
    {
        [SerializeField] private Transform player, figure, torso, head;
        private Quaternion restFacing;

        public void Configure(Transform visitor, Transform model, Transform chest, Transform face)
        {
            player = visitor;
            figure = model;
            torso = chest;
            head = face;
        }

        private void Awake() => restFacing = figure.localRotation;

        private void LateUpdate()
        {
            float turn = 0f;
            if (player)
            {
                var toward = transform.InverseTransformPoint(player.position);
                toward.y = 0f;
                if (toward.sqrMagnitude is > .04f and < 30.25f)
                    turn = Mathf.Clamp(Vector3.SignedAngle(restFacing * Vector3.forward, toward, Vector3.up), -48f, 48f);
            }

            var facing = restFacing * Quaternion.Euler(0f, turn * .76f, 0f);
            figure.localRotation = Quaternion.Slerp(figure.localRotation, facing, 1f - Mathf.Exp(-5f * Time.deltaTime));
            float breath = Mathf.Sin(Time.time * 2.2f);
            torso.localRotation = Quaternion.Euler(breath * 1.45f, 0f, breath * .65f);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(breath * .85f, turn * .24f, -3f),
                1f - Mathf.Exp(-6f * Time.deltaTime));
        }
    }
}
