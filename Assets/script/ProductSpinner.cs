using UnityEngine;

public class ProductSpinner : MonoBehaviour
{
    [Header("Product Info")]
    public string productName = "Christmas Chocolate";
    [TextArea(2, 4)]
    public string productDescription = "Rich festive chocolate box with holiday clearance savings.";
    public int snowmanPartNumber = 1;

    [Header("Rotation Settings")]
    public float rotationSpeed = 0.35f;

    private Quaternion initialLocalRotation;
    private bool isDragging = false;
    private Vector3 lastPointerPosition;

    private void Awake()
    {
        initialLocalRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        isDragging = false;

        // Reset spin back to default angle on each new scan/enable
        transform.localRotation = initialLocalRotation;

        if (ProductHudUI.Instance != null)
        {
            ProductHudUI.Instance.ShowProduct(this);
        }
    }

    private void OnDisable()
    {
        isDragging = false;
        // Intentionally NOT hiding ProductHudUI here so the description & Add to Cart button stay up
    }

    private void OnMouseDown()
    {
        isDragging = true;
        lastPointerPosition = Input.mousePosition;
    }

    private void Update()
    {
        if (!isDragging) return;

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            return;
        }

        Vector3 currentPointerPosition = Input.mousePosition;
        float deltaX = currentPointerPosition.x - lastPointerPosition.x;

        transform.Rotate(Vector3.up, -deltaX * rotationSpeed, Space.Self);

        lastPointerPosition = currentPointerPosition;
    }
}