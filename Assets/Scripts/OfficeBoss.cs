using System;
using UnityEngine;
using UnityEngine.Serialization;

public class OfficeBoss : MonoBehaviour
{
    public Animator animator;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Awake()
    {
        if (animator != null)
            animator.Play("Idle", 0, 0f);
    }
}
