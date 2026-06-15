using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuControllers : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    
    public void IrACityNight()
    {
        SceneManager.LoadScene("CityNightMap");
    }

    public void IrACarSelection()
    {
        SceneManager.LoadScene("CarSelection");
    }
}
