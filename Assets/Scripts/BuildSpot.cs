using UnityEngine;
using UnityEngine.InputSystem;
// Add this to each permitted build location. A Collider2D is required.
[RequireComponent(typeof(Collider2D))]
public class BuildSpot : MonoBehaviour
{
    [SerializeField] private bool occupied;
    public bool Occupied { get => occupied; set => occupied = value; }
}
