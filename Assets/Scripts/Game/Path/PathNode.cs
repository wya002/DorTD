using UnityEngine;

namespace GoldorTD.Game.Pathing
{
    public class PathNode : MonoBehaviour
    {
        [SerializeField] private PathNode nextNode;

        public PathNode NextNode => nextNode;
        public Vector3 Position => transform.position;
    }
}
