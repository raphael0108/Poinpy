using UnityEngine;

namespace Poinpy.Core.Debugging
{
    /// <summary>Tự phát lần lượt các state của Animator – dùng trong scene test animation.</summary>
    [RequireComponent(typeof(Animator))]
    public class AnimatorStateCycler : MonoBehaviour
    {
        [SerializeField] private string[] states = { "Idle" };
        [SerializeField] private float secondsPerState = 2f;

        private Animator animator;
        private int index;
        private float timer;

        public string CurrentState => states != null && states.Length > 0 ? states[index] : null;

        public void Configure(string[] newStates, float seconds)
        {
            states = newStates;
            secondsPerState = seconds;
        }

        private void Awake() => animator = GetComponent<Animator>();

        private void OnEnable()
        {
            index = 0;
            timer = 0f;
            Play();
        }

        private void Update()
        {
            if (states == null || states.Length <= 1) return;
            timer += Time.deltaTime;
            if (timer < secondsPerState) return;
            timer = 0f;
            index = (index + 1) % states.Length;
            Play();
        }

        private void Play()
        {
            if (animator != null && !string.IsNullOrEmpty(CurrentState))
                animator.Play(CurrentState, 0, 0f);
        }
    }
}
