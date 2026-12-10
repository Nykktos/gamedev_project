using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LifeSystem : MonoBehaviour
{
    [SerializeField] private int maxLives = 5;
    [Header("Hearts UI")]
    [SerializeField] private Image[] hearts;        // drag the heart images in, left to right
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite emptyHeart;     // optional; leave empty to hide lost hearts instead

    public int Lives { get; private set; }

    private void Awake()
    {
        Lives = maxLives;
        UpdateUI();
    }

    // Returns true if that was the last life
    public bool LoseLife()
    {
        Lives = Mathf.Max(0, Lives - 1);
        UpdateUI();
        return Lives <= 0;
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateUI()
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            bool alive = i < Lives;

            if (emptyHeart != null)
            {
                hearts[i].enabled = true;
                hearts[i].sprite = alive ? fullHeart : emptyHeart;
            }
            else
            {
                hearts[i].enabled = alive;
                hearts[i].sprite = fullHeart;
            }
        }
    }

    public void SetLives(int value)
    {
        Lives = Mathf.Clamp(value, 1, maxLives);
        UpdateUI();
    }
}