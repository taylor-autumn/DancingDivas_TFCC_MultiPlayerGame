using UnityEngine;
using System;

public class audioManager : MonoBehaviour
{
    public static audioManager instance;

    [Header("Audio Sources")]
    public AudioSource bgMusic;
    public AudioSource fx;

    [Header("Sound FX Audio Clips")]
    public AudioClip placeholder;

    [SerializeField] private AudioSource loopSourceA;
    [SerializeField] private AudioSource loopSourceB;
    [SerializeField] private double nextLoopDspTime;
    [SerializeField] private bool useLoopSourceA;

    [SerializeField] private float loopInterval = 4.0f; // Duration of the loop in seconds

    [SerializeField] private float timer = 0f;


    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogError("There is another thing that is not the audio manager instance, destroying it.");
            Destroy(this);
        }

        instance = this;
        //singleton ref of this script
    }


    


    private void ScheduleLoopMusic()
    {

        // Schedule against the raw audio clock; never reset the continuous gameplay clock.
        double dspTime = AudioSettings.dspTime;
        if (dspTime >= nextLoopDspTime)
        {
            // A stall longer than the lead time cannot be repaired seamlessly.
            // Skip missed starts instead of shifting every later loop off the beat grid.
            double missedLoops = Math.Floor((dspTime - nextLoopDspTime) / loopInterval) + 1;
            nextLoopDspTime += missedLoops * loopInterval;
            Debug.LogWarning("Missed a music scheduling deadline. Skipped to the next original loop boundary; check long stalls or increase Music Schedule Ahead.");
        }

        if (useLoopSourceA)
        {
            loopSourceA.PlayScheduled(nextLoopDspTime);
        }
        else
        {
            loopSourceB.PlayScheduled(nextLoopDspTime);
        }
        useLoopSourceA = !useLoopSourceA;
        nextLoopDspTime += loopInterval;
    }

}
