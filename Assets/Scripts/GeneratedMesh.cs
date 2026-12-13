using UnityEngine;

namespace Shiosai
{
    // The runtime mesh belongs to this chunk alone. This also releases old
    // avatars when a guest leaves the session or changes their jacket.
    [RequireComponent(typeof(MeshFilter))]
    public sealed class GeneratedMesh : MonoBehaviour
    {
        void OnDestroy()
        {
            Mesh mesh=GetComponent<MeshFilter>().sharedMesh;
            if(mesh)Destroy(mesh);
        }
    }
}
