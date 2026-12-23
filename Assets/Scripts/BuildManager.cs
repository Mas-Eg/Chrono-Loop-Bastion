using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BuildManager : MonoBehaviour
{
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Tower towerPrefab;
    [SerializeField] private int towerCost = 50;
    [SerializeField] private LayerMask buildableMask = ~0;

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (towerPrefab == null || worldCamera == null)
            return;

        Vector2 screenPosition = mouse.position.ReadValue();
        Ray ray = worldCamera.ScreenPointToRay(screenPosition);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, buildableMask);

        if (hit.collider == null || hit.collider.GetComponent<Tower>() != null)
            return;

        if (GameManager.Instance.SpendGold(towerCost))
            Instantiate(towerPrefab, hit.collider.transform.position, Quaternion.identity);
    }
}
