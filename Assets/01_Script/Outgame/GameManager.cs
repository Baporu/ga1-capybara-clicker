using UnityEngine;

public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance => _instance;


    [SerializeField] private double _clickPower = 1f;
    [SerializeField] private double _autoPower = 1f;

    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }
}