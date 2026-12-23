using UnityEngine;

namespace Bastion.Player
{
    /// <summary>
    /// 플레이어 이동. 지금은 입력값만큼 좌우로 옮기고, 움직이는 방향을 바라보게 한다.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 7f;

        PlayerInputReader input;

        public int FacingDirection { get; private set; } = 1;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
        }

        void Update()
        {
            transform.position += Vector3.right * (input.MoveX * moveSpeed * Time.deltaTime);
            UpdateFacing(input.MoveX);
        }

        void UpdateFacing(float moveX)
        {
            if (Mathf.Abs(moveX) < 0.01f)
                return;

            int direction = moveX > 0f ? 1 : -1;
            if (direction == FacingDirection)
                return;

            FacingDirection = direction;
            // 크기(Scale)를 뒤집는 대신 Y축으로 180도 돌려 자식 오브젝트까지 함께 뒤집는다.
            transform.rotation = Quaternion.Euler(0f, direction > 0 ? 0f : 180f, 0f);
        }
    }
}
