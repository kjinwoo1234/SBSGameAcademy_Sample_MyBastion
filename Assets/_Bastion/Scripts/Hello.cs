using UnityEngine;

public class Hello : MonoBehaviour
{
    [SerializeField] string message = "안녕, 유니티!";
    [SerializeField] int repeat = 3;

    int frameCount;

    void Start()
    {
        Debug.Log(message);
    }

    void Update()
    {
        if (frameCount < repeat)
        {
            frameCount++;
            Debug.Log("Update " + frameCount + "번째 실행");
        }
    }
}
