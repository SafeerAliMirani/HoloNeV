using UnityEngine;

public class NeuronController : MonoBehaviour
{
    public NeuronRenderer neuronRenderer;
    public float placementDistance = 1.5f;
    public float rotationSpeed = 30f;
    public float minScale = 0.1f;
    public float maxScale = 5f;
    public float scaleStep = 0.05f;

    private float scale = 1f;
    private float angle;
    private bool rotating;

    void Start()
    {
        if (!neuronRenderer) neuronRenderer = GetComponent<NeuronRenderer>();
        if (!neuronRenderer)
        {
            Debug.LogError("NeuronController: NeuronRenderer not found.");
            enabled = false;
            return;
        }

        var cam = Camera.main.transform;
        neuronRenderer.transform.position = cam.position + cam.forward * placementDistance;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) rotating = !rotating;

        if (rotating)
        {
            angle += rotationSpeed * Time.deltaTime;
            neuronRenderer.UpdateRotation(angle);
        }

        if (Input.GetKey(KeyCode.H) && scale + scaleStep <= maxScale)
            neuronRenderer.UpdateScale(scale += scaleStep);
        else if (Input.GetKey(KeyCode.J) && scale - scaleStep >= minScale)
            neuronRenderer.UpdateScale(scale -= scaleStep);
    }
}
