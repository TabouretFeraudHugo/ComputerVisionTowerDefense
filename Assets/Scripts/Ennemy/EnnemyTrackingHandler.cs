using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnnemyTrackingHandler : MonoBehaviour
{
    [SerializeField] private Transform player;
    Rigidbody2D rb;
    Collider2D col;
    private bool isAttacking = false;
    public float speed = 5f;
    public float attackDamage = 1f;
    public float attackSpeed = 1f;
    // Start is called before the first frame update
    void Start()
    {
        rb = this.GetComponent<Rigidbody2D>();
        col = this.GetComponent<Collider2D>();
    }

    void Update()
    {
        if (isAttacking)
        {
            // Attack logic here
        }
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (!isAttacking)
        {
            rb.velocity = (player.position - transform.position).normalized * speed;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            isAttacking = true;
            rb.velocity = Vector2.zero;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            isAttacking = false;
        }
    }
}
