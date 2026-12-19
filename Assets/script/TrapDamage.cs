
using UnityEngine;

public class TrapDamage : MonoBehaviour
{
    public enum TrapType
    {
        Bomb,
        RotatingSaw,
        Hammer,
        PressTrap,
        SoccerBall,
        TraphomeMid,
        Blade,
        Punchtrap

    }

    [Header("Trap Settings")]
    public TrapType trapType;

    [Header("Damage Settings")]
    public int bombDamage = 1;
    public int sawDamage = 1;
    public int hammerDamage = 5;
    public int pressDamage = 2;
    public int soccerBallDamage = 3;
    public int traphomeMidDamage = 4;
    public int bladeDamage = 5;
    public int punchtrapDamage = 2;

    private bool alreadyHit = false;

    private void OnTriggerEnter(Collider other)
    {
        if (trapType == TrapType.Hammer)
        {
            CrowdManager owner = other.GetComponentInParent<CrowdManager>();
            if (owner == null) return;

            Transform runner = other.transform;
            while (runner != owner.transform && runner.parent != owner.transform)
                runner = runner.parent;

            if (runner != owner.transform)
                owner.RemoveHitRunner(runner.gameObject);
            return;
        }

        if (alreadyHit)
            return;

        CrowdManager crowd =
            other.GetComponentInParent<CrowdManager>();

        if (crowd == null)
            return;

        alreadyHit = true;

        switch (trapType)
        {
            case TrapType.Bomb:
                Bomb(crowd);
                break;

            case TrapType.RotatingSaw:
                RotatingSaw(crowd);
                break;


            case TrapType.PressTrap:
                PressTrap(crowd);
                break;
            case TrapType.SoccerBall:
                ApplySoccerBallDamage(crowd);
                break;
            case TrapType.TraphomeMid:
                ApplyTraphomeMidDamage(crowd);
                break;
            case TrapType.Blade:
                ApplyBladeDamage(crowd);
                break;
            case TrapType.Punchtrap:
                ApplyPunch(crowd);
                break;


        }
    }


    //trying
    public int Damage
    {
        get
        {
            switch (trapType)
            {
                case TrapType.Bomb: return bombDamage;
                case TrapType.RotatingSaw: return sawDamage;
                case TrapType.Hammer: return hammerDamage;
                case TrapType.PressTrap: return pressDamage;
                case TrapType.SoccerBall: return soccerBallDamage;
                case TrapType.TraphomeMid: return traphomeMidDamage;
                case TrapType.Blade: return bladeDamage;
                case TrapType.Punchtrap: return punchtrapDamage;
                default: return 0;
            }
        }
    }
    // Bomb
    private void Bomb(CrowdManager crowd)
    {
        crowd.RemovePlayers(bombDamage);

        Debug.Log("Bomb Damage: " + bombDamage);

        Destroy(gameObject);
    }

    // Rotating Saw
    private void RotatingSaw(CrowdManager crowd)
    {
        crowd.RemovePlayers(sawDamage);

        Debug.Log("Saw Damage: " + sawDamage);
    }


    // Press Trap
    private void PressTrap(CrowdManager crowd)
    {
        crowd.RemovePlayers(pressDamage);

        Debug.Log("Press Trap Damage: " + pressDamage);
    }
    private void ApplySoccerBallDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(soccerBallDamage);
        Debug.Log("Soccer Ball Damage: " + soccerBallDamage);
    }
    private void ApplyTraphomeMidDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(traphomeMidDamage);
        Debug.Log("Trap Home Mid Damage: " + traphomeMidDamage);
    }
    private void ApplyBladeDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(bladeDamage);
        Debug.Log("Blade Damage: " + bladeDamage);
    }
    private void ApplyPunch(CrowdManager crowd)
    {
        crowd.RemovePlayers(punchtrapDamage);
        Debug.Log("Punch Trap Damage: " + punchtrapDamage);
    }
}
