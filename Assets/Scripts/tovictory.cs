using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class tovictory : MonoBehaviour
{
    public void OnCollisionEnter2D(Collision2D collision)
    {
        int score1;
        tovictory tv = new tovictory;
        tv = score1.ChangeScore(score);
        if (collision.gameObject.tag == "Vdoor" && tv.score=>7)
        {

            SceneManager.LoadScene("won scene");
        }
    }
}
