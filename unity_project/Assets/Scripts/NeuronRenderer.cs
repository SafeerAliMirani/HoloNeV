using UnityEngine;
using UnityEngine.XR;

public class NeuronRenderer : MonoBehaviour
{
    public Mesh instanceMesh;
    public Material instanceMaterial;
    [Range(0.0001f, 0.1f)]
    public float particleSize = 0.01f;
    public Color neuronColor = Color.white;

    private ComputeBuffer positionBuffer;
    private ComputeBuffer argsBuffer;
    private readonly uint[] args = new uint[5];
    private int instanceCount;
    private float scale = 1f;
    private float angle;
    private bool ready;

    void OnEnable()
    {
        if (instanceMesh == null || instanceMaterial == null)
        {
            Debug.LogError("NeuronRenderer: assign mesh and material.");
            enabled = false;
            return;
        }
        if (XRSettings.enabled)
            XRSettings.useOcclusionMesh = false;
    }

    public void InitializeNeurons(Vector3[] positions)
    {
        if (positions == null || positions.Length == 0) return;

        instanceCount = positions.Length;
        scale = 1f;
        angle = 0f;

        ReleaseBuffers();

        positionBuffer = new ComputeBuffer(instanceCount, 12);   // float3 per neuron
        positionBuffer.SetData(positions);

        argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        args[0] = instanceMesh.GetIndexCount(0);
        args[1] = (uint)instanceCount;
        args[2] = instanceMesh.GetIndexStart(0);
        args[3] = instanceMesh.GetBaseVertex(0);
        argsBuffer.SetData(args);

        instanceMaterial.SetBuffer("_PositionBuffer", positionBuffer);
        instanceMaterial.SetFloat("_PointSize", particleSize);
        instanceMaterial.SetColor("_Color", neuronColor);
        instanceMaterial.enableInstancing = true;

        transform.localScale = Vector3.one * scale;
        transform.localRotation = Quaternion.identity;
        ready = true;
    }

    public void UpdateScale(float newScale)
    {
        if (!ready) return;
        scale = newScale;
        transform.localScale = Vector3.one * scale;
    }

    public void UpdateRotation(float degrees)
    {
        if (!ready) return;
        angle = degrees;
        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    void Update()
    {
        if (!ready) return;

        instanceMaterial.SetMatrix("_CloudToWorld", transform.localToWorldMatrix);

        var bounds = new Bounds(transform.position, Vector3.one * 1000f);
        Graphics.DrawMeshInstancedIndirect(instanceMesh, 0, instanceMaterial, bounds, argsBuffer,
            0, null, UnityEngine.Rendering.ShadowCastingMode.Off, true, gameObject.layer);
    }

    void OnDisable() => ReleaseBuffers();
    void OnDestroy() => ReleaseBuffers();

    private void ReleaseBuffers()
    {
        positionBuffer?.Release();
        positionBuffer = null;
        argsBuffer?.Release();
        argsBuffer = null;
    }
}
