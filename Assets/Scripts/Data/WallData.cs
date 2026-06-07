using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "WallData", menuName = "Data/Wall Data")]
public class WallData : ScriptableObject
{
    public enum WallType
    {
        L_Normal,
        L_End,
        C,
        W
    }
    
    public WallType wallType;
    public Material[] validMaterials;
    public GameObject wallPrefab;
    public Vector3 dimensions;

    private GameObject _lastPrefab;

    private void OnValidate()
    {
        if (wallPrefab == _lastPrefab)
            return;
        
        _lastPrefab = wallPrefab;
        dimensions = GetMeshSize();
    }
    
    private Vector3 GetMeshSize()
    {
        if (wallPrefab == null)
            return Vector3.zero;
        
        MeshFilter meshFilter = wallPrefab.GetComponentInChildren<MeshFilter>();

        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            return Vector3.zero;
        }
    
        Vector3 meshSize = meshFilter.sharedMesh.bounds.size;
        Vector3 scale = meshFilter.transform.lossyScale;

        return new Vector3(
            meshSize.x * Mathf.Abs(scale.x),
            meshSize.y * Mathf.Abs(scale.y),
            meshSize.z * Mathf.Abs(scale.z)
        );
    }
    
    
}
