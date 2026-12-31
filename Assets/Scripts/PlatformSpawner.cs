using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlatformSpawner : MonoBehaviour
{
    public GameObject PlatformPrefab;
    public GameObject brokenPlatform;
    public GameObject[] movingPlatform;
    public GameObject spikePlatform;

    private float minX = -1.68f, maxX = 1.68f;

    public float platform_spawn_timer = 1f;
    private float spawnTime;
    private int spawnCount;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        spawnTime += Time.deltaTime;

        if (spawnTime > platform_spawn_timer)
        {
            spawnCount++;

            Vector3 temp = transform.position;
            temp.x = Random.Range(minX, maxX);

            if (spawnCount < 2)
            {
                Instantiate(PlatformPrefab, temp, Quaternion.identity);
            }

            else if (spawnCount == 2)
            {
                if (Random.Range(0, 4) > 0)
                {
                    Instantiate(PlatformPrefab, temp, Quaternion.identity);
                }

                else
                {
                    Instantiate(
                    movingPlatform[Random.Range(0, movingPlatform.Length)],
                        temp, Quaternion.identity);
                }
            }

            else if (spawnCount == 3)
            {

                if (Random.Range(0, 8) > 0)
                {

                     Instantiate(PlatformPrefab, temp, Quaternion.identity);

                }
                else
                {

                     Instantiate(spikePlatform, temp, Quaternion.identity);

                }
            }

            else if (spawnCount == 4)
            {

                if (Random.Range(0, 2) > 0)
                {

                    Instantiate(PlatformPrefab, temp, Quaternion.identity);

                }
                else
                {

                    Instantiate(brokenPlatform, temp, Quaternion.identity);

                }

                spawnCount = 0;

            }

            spawnTime = 0;
        }
    }
}
