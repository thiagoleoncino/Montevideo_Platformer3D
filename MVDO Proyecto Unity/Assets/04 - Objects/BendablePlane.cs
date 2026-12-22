using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[ExecuteAlways]
public class BendablePlane : MonoBehaviour
{
    [Header("Tamaño")]
    public float width = 8f;
    public float length = 20f;
    public int widthSegments = 24;   // más segmentos = curva más suave
    public int lengthSegments = 40;

    [Header("Dobleces (grados)")]
    [Range(-360, 360)] public float bendYaw = 0f;     // curva izquierda/derecha
    [Range(-180, 180)] public float bendPitch = 0f;   // sube/baja a lo largo
    [Range(0, 180)]    public float bendAcross = 180f; // perfil en U (180 = semicírculo)

    public bool updateCollider = true;

    void OnValidate() { Rebuild(); }
    void Start() { Rebuild(); }

    // Dobla el par (s, o) sobre un arco. s = coordenada a lo largo del arco, o = offset perpendicular.
    static void Bend(ref float s, ref float o, float angleDeg, float arcLength)
    {
        float angle = angleDeg * Mathf.Deg2Rad;
        if (Mathf.Abs(angle) < 0.0001f) return;

        float R = arcLength / angle;       // radio del arco
        float phi = s / R;
        float r = R - o;
        s = r * Mathf.Sin(phi);
        o = R - r * Mathf.Cos(phi);
    }

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        int vx = widthSegments + 1;
        int vz = lengthSegments + 1;
        var verts = new Vector3[vx * vz];
        var uvs = new Vector2[vx * vz];

        for (int iz = 0; iz < vz; iz++)
        {
            for (int ix = 0; ix < vx; ix++)
            {
                float u = ix / (float)widthSegments;
                float v = iz / (float)lengthSegments;

                float x = (u - 0.5f) * width;   // centrado en X
                float y = 0f;
                float z = v * length;           // empieza en Z=0

                // 1) Perfil en U (dobla X sobre Y)
                Bend(ref x, ref y, bendAcross, width);

                // 2) Curva vertical (dobla Z sobre Y)
                Bend(ref z, ref y, bendPitch, length);

                // 3) Curva en planta (dobla Z sobre X)
                Bend(ref z, ref x, bendYaw, length);

                verts[iz * vx + ix] = new Vector3(x, y, z);
                uvs[iz * vx + ix] = new Vector2(u, v);
            }
        }

        var tris = new int[widthSegments * lengthSegments * 6];
        int t = 0;
        for (int iz = 0; iz < lengthSegments; iz++)
        {
            for (int ix = 0; ix < widthSegments; ix++)
            {
                int a = iz * vx + ix;
                int b = a + vx;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        }

        var mesh = new Mesh { name = "BendablePlane" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;

        if (updateCollider)
        {
            var mc = GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = mesh;
        }
    }
}