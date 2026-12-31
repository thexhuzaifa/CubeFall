using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Platforms : MonoBehaviour
{
    public float speed = 2f;
    public bool is_crack, is_left, is_right, is_spike;
    Animator anim;

    int boundY = 6;


    // Start is called before the first frame update

    private void OnEnable()
    {

    }


    void Start()
    { 
        anim = GetComponent<Animator>();

       
    }

    private void Update()
    {
        move();

        if (transform.position.y > boundY)
        {
            Destroy(gameObject);
        }
    }

    public void move()
    {
        Vector3 temp = transform.position;
        temp.y += speed * Time.deltaTime;
        transform.position = temp;
    }

    void deactivate()
    {
        this.gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (is_spike)
        {
            if (collision.tag == "Player")
            {
                //UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                GameObject.Find("Player").GetComponent<Mainplayer>().GameOver();
                GameObject.Find("Player").GetComponent<Mainplayer>().hitSound();
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (is_crack)
        {
            anim.Play("crack");
            Invoke("deactivate", 1f);
            collision.gameObject.GetComponent<Mainplayer>().BreakPlatformLandSound();
        }

        if (collision.gameObject.tag == "Player")
        {
            collision.gameObject.GetComponent<Mainplayer>().ScoreSystem();
        }

        if (is_left || is_right)
        {
            collision.gameObject.GetComponent<Mainplayer>().platformLandSound();
        }

        if(!is_left && !is_right && !is_spike && !is_crack)
        {
            collision.gameObject.GetComponent<Mainplayer>().platformLandSound();
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (is_left)
        {
            collision.gameObject.GetComponent<Mainplayer>().change_speed(-1.8f);           
        }

        if (is_right)
        {
            collision.gameObject.GetComponent<Mainplayer>().change_speed(1.8f);          
        }
    }
}
