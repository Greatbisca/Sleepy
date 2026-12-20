
using UnityEngine;
using System.Collections.Generic;

public class WindMovement : MonoBehaviour
{
    [Header("Wind Settings")]
    public float windStrength = 0.2f;
    public float windSpeed = 2f;
    public float topInfluence = 1f;

    private class MeshData
    {
        public MeshFilter filter;
        public Vector3[] originalVertices;
    }

    private List<MeshData> meshes = new List<MeshData>();

    private void Awake()
    {
        // Find every mesh, including children
        MeshFilter[] filters =
            GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter filter in filters)
        {
            // Create an independent mesh instance
            Mesh mesh = filter.mesh;

            meshes.Add(new MeshData
            {
                filter = filter,
                originalVertices = mesh.vertices
            });
        }
    }

    private void Update()
    {
        ApplyWind();
    }

    private void ApplyWind()
    {
        float lean = Mathf.Sin(Time.time * windSpeed);

        Camera cam = Camera.main;

        Vector3 cameraRight = cam != null
            ? cam.transform.right
            : transform.right;

        Vector3 rootCameraRight =
            transform.InverseTransformVector(cameraRight);

        foreach (MeshData data in meshes)
        {
            if (data.filter == null)
                continue;

            Mesh mesh = data.filter.mesh;

            Vector3[] vertices = new Vector3[
                data.originalVertices.Length
            ];

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 original = data.originalVertices[i];

                // Get vertex position relative to clock root
                Vector3 rootPosition = transform.InverseTransformPoint(
                    data.filter.transform.TransformPoint(original)
                );

                // Higher vertices move more
                float heightMask = Mathf.Pow(
                    Mathf.Clamp01(rootPosition.y * topInfluence),
                    1.5f
                );

                // Horizontal wind movement
                Vector3 horizontalMovement =
                    rootCameraRight * lean * windStrength * heightMask;

                // Slight vertical movement
                Vector3 verticalMovement =
                    Vector3.down * Mathf.Abs(lean)
                    * (windStrength * 0.5f) * heightMask;

                Vector3 rootMovement =
                    horizontalMovement + verticalMovement;

                // Convert movement into the child's local space
                Vector3 worldMovement =
                    transform.TransformVector(rootMovement);

                Vector3 localMovement =
                    data.filter.transform.InverseTransformVector(
                        worldMovement
                    );

                vertices[i] = original + localMovement;
            }

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }
    }
}
