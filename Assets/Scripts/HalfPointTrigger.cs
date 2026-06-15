using UnityEngine;

public class HalfPointTrigger : MonoBehaviour
{
    public GameObject LapCompleteTrig;
    public GameObject HalfLapTrig;

    private void OnTriggerEnter(Collider other)
    {
        // Busca el tag Player en el objeto o en cualquier padre
        if (!other.transform.root.CompareTag("Player")) return;

        LapCompleteTrig.GetComponent<Collider>().enabled = true;
        HalfLapTrig.GetComponent<Collider>().enabled = false;
    }
}