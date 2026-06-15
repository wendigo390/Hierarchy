using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

public partial class ControladorIntro : MonoBehaviour
{
    [Header("Referencias de Objetos")]
    public CanvasGroup imagenEstaticaGroup; // Portada inicial
    public GameObject pantallaVideo;        // Objeto del video
    public CanvasGroup videoGroup;          // CanvasGroup del video (para el desvanecido final)
    public GameObject mainMenu;             // El menú final
    public CanvasGroup insertCoinGroup;     // Texto "Insert Coin"

    public VideoPlayer videoPlayer;

    [Header("Ajustes")]
    public float velocidadTransicionInicial = 3.33f; // Para los 0.3s de la entrada
    public float duracionDesvanecidoFinal = 0.3f;    // Para la salida al menú
    public float intervaloParpadeo = 0.6f;

    private bool yaIniciado = false;

    void Start()
    {
        // Estado Inicial
        mainMenu.SetActive(false);
        pantallaVideo.SetActive(false);

        // Aseguramos que el video empiece visible para cuando se active
        if (videoGroup != null) videoGroup.alpha = 1f;

        imagenEstaticaGroup.alpha = 1f;
        imagenEstaticaGroup.gameObject.SetActive(true);

        // Suscribirse al evento de final de video
        videoPlayer.loopPointReached += AlTerminarVideo;

        StartCoroutine(ParpadeoEsperandoMoneda());
    }

    void Update()
    {
        // Detectar inicio por tecla C o Click
        if (!yaIniciado && (Input.GetKeyDown(KeyCode.C) || Input.GetMouseButtonDown(0)))
        {
            yaIniciado = true;
            StopAllCoroutines();
            StartCoroutine(SecuenciaTransicionEntrada());
        }
    }

    IEnumerator ParpadeoEsperandoMoneda()
    {
        while (!yaIniciado)
        {
            insertCoinGroup.alpha = 0;
            yield return new WaitForSeconds(intervaloParpadeo);
            insertCoinGroup.alpha = 1;
            yield return new WaitForSeconds(intervaloParpadeo);
        }
    }

    IEnumerator SecuenciaTransicionEntrada()
    {
        // --- NUEVO: Efecto de confirmación de moneda ---
        // Hacemos que parpadee muy rápido 3 veces (0.05s cada cambio)
        for (int i = 0; i < 3; i++)
        {
            insertCoinGroup.alpha = 1;
            yield return new WaitForSeconds(0.05f);
            insertCoinGroup.alpha = 0;
            yield return new WaitForSeconds(0.05f);
        }
        // -----------------------------------------------

        // Preparar video
        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared) yield return null;

        // Activamos el menú de fondo y el video encima
        mainMenu.SetActive(true);
        pantallaVideo.SetActive(true);
        videoPlayer.Play();

        // Desvanecer imagen estática (Entrada al video) en 0.3s
        float velocidad = 1.0f / 0.3f;
        while (imagenEstaticaGroup.alpha > 0)
        {
            imagenEstaticaGroup.alpha -= Time.deltaTime * velocidad;
            yield return null;
        }
        imagenEstaticaGroup.gameObject.SetActive(false);
    }


    void AlTerminarVideo(VideoPlayer vp)
    {
        // En lugar de apagarlo de golpe, llamamos a la transición de salida
        StartCoroutine(SecuenciaTransicionSalida());
    }

    IEnumerator SecuenciaTransicionSalida()
    {
        float velocidad = 1.0f / duracionDesvanecidoFinal;

        // Desvanecer el video para revelar el MainMenu que ya está detrás
        while (videoGroup.alpha > 0)
        {
            videoGroup.alpha -= Time.deltaTime * velocidad;
            yield return null;
        }

        // Limpieza final
        pantallaVideo.SetActive(false);
        insertCoinGroup.gameObject.SetActive(false);
        Debug.Log("Transición al Menú Principal completada");
    }
}
