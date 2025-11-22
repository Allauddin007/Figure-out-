using UnityEngine;

public class SpiderTrigger : MonoBehaviour
{
    public GameManager gm;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.CompareTag("Trophy"))
        {     
            StartCoroutine(gm.SpiderGrabTrophy());
        }
        if (collision.CompareTag("Ray"))
        { 
            
            collision.gameObject.SetActive(false);
        }
    }
}
