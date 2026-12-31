using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBounds : MonoBehaviour
{

    private float minX = -2.18f, maxX = 2.18f;
    bool gameover;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        checkBounds();

        if (!gameover)
        {
            if (transform.position.y < -7.55f)
            {
                gameover = true;

                //UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                GetComponent<Mainplayer>().GameOver();
                GetComponent<Mainplayer>().hitSound();
            }
        }

    }

    // Called after a rewarded revive so falling off the bottom counts again.
    public void ResetGameOver()
    {
        gameover = false;
    }

    private void checkBounds()
    {
        Vector2 temp = transform.position;
        if (temp.x < minX)
        {
            temp.x = minX;
        }

        else if (temp.x > maxX)
        {
            temp.x = maxX;
        }

        transform.position = temp;
    }
}
