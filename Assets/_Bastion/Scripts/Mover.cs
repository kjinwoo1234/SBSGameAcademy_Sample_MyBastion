using UnityEngine;

public class Mover : MonoBehaviour
{
    [SerializeField] float speed = 2f;
    [SerializeField] float range = 3f;

    float startX;
    int direction = 1;

    void Start()
    {
        startX = transform.position.x;
    }

    void Update()
    {
        transform.position += Vector3.right * (direction * speed * Time.deltaTime);

        float offset = transform.position.x - startX;
        if (offset > range)
            direction = -1;
        else if (offset < -range)
            direction = 1;
    }
}
