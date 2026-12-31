using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BGscroll : MonoBehaviour
{
    public float scrollSpeed = 0.3f;
    private MeshRenderer mesh_renderer;

    private void Awake()
    {
          mesh_renderer = GetComponent<MeshRenderer>();
    }

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Scroll();   
    }

    void Scroll()
    {
        Vector2 offset = mesh_renderer.sharedMaterial.GetTextureOffset("_MainTex");
        offset.y += Time.deltaTime * scrollSpeed;

        mesh_renderer.sharedMaterial.SetTextureOffset("_MainTex", offset);
    }
}
