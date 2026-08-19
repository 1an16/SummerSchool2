using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Boat Timer")]
    public float boatLifeTime = 30f;   // 船存在时间，可在Inspector修改

    private GameObject boat;


    void Start()
    {
        // 根据Tag寻找船
        boat = GameObject.FindGameObjectWithTag("Boat");

        if (boat != null)
        {
            Invoke(nameof(DestroyBoat), boatLifeTime);
        }
        else
        {
            Debug.LogWarning("No Boat object found with tag Boat!");
        }
    }


    void DestroyBoat()
    {
        if (boat != null)
        {
            Destroy(boat);
            Debug.Log("Boat destroyed!");
        }
    }
}