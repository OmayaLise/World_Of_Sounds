using System.Collections.Generic;
using UnityEngine;

public class MultiVoicesProcedural : MonoBehaviour
{
    [System.Serializable]
    public class Voice
    {
        public enum WaveType { Sine, Triangle, Square, Saw }
        public WaveType waveType = WaveType.Sine;
        public float amplitude = 0.3f;
        public float detune = 0f;
        [HideInInspector] public float phase;
        [HideInInspector] public float fade = 0.0001f;
        [HideInInspector] public float currentValue;
        [HideInInspector] public float targetValue;
        [HideInInspector] public float currentFreq;
        [HideInInspector] public float nextNoteTime;
        [HideInInspector] public bool noteChangePending;
        [HideInInspector] public bool silencePending;
    }

    [System.Serializable]
    public class Instrument
    {
        public enum InstrumentPreset { SoftLead, Bass, ChordsPad, Arpeggio, Pluck, SoftPad, Percu }
        public string name = "Instrument";
        public List<Voice> voices = new List<Voice>();
        public float bpm = 80f;
        [HideInInspector] public float currentTempo;
        [HideInInspector] public float nextTempoChange;
        public float baseAmplitude = 0.3f;
        public List<float[]> melodySets = new List<float[]>();
        [HideInInspector] public int currentMelodyIndex;
        [HideInInspector] public int currentNoteIndex;
        [HideInInspector] public bool isSilent;
        [HideInInspector] public float nextSilenceToggleTime;
        [HideInInspector] public bool nextMelodyChangePending;
        [HideInInspector] public float currentVolume = 1f;
        [HideInInspector] public float targetVolume = 1f;
        [HideInInspector] public float fadeSpeed = 0.5f;
        public bool isBonusInstrument = false;
        public bool isActive = true;
        public float nextActivationTime = 0f;
        public float activeDuration = 0f;
        public float deactivationTime = 0f;

    }

    [Header("Available Preset Instruments")]
    [SerializeField]
    private List<AvailableInstrument> availableInstruments = new List<AvailableInstrument>();

    [SerializeField] public List<Instrument> instruments = new List<Instrument>();
    private int sampleRate;
    private float globalTempoMultiplier = 1f;
    private float nextTempoEventTime = 0f;
    private float tempoEventDuration = 0f;
    private bool tempoEventActive = false;
    private float tempoEventTarget = 1f;
    public enum PresetType { BuiltIn, Custom }

    [System.Serializable]
    public class AvailableInstrument
    {
        public PresetType presetType = PresetType.BuiltIn;
        public Instrument.InstrumentPreset builtInPreset;
        public Instrument customInstrument;
    }

    void Awake()
    {
        sampleRate = AudioSettings.outputSampleRate;
        SetupDefaultInstruments();

        foreach (var inst in instruments)
            InitializeInstrument(inst);
    }

    // Creates default instrument presets if none are defined in the custom list of instrument
    void SetupDefaultInstruments()
    {
        instruments = new List<Instrument>();

        foreach (var entry in availableInstruments)
        {
            if (entry.presetType == PresetType.BuiltIn)
                instruments.Add(CreateInstrumentFromPreset(entry.builtInPreset));
            else if (entry.presetType == PresetType.Custom && entry.customInstrument != null)
                instruments.Add(entry.customInstrument);
        }

        foreach (var inst in instruments)
        {
            if (inst.name == "PluckedLead" || inst.name == "PercussivePluck" || inst.name == "SoftPad")
            {
                inst.isBonusInstrument = true;
                inst.isActive = false;
                inst.currentVolume = 0f;
                inst.targetVolume = 0f;
                inst.nextActivationTime = Time.time + Random.Range(10f, 40f); 
            }
        }


        if (instruments.Count == 0)
        {
            instruments.Add(CreateInstrumentFromPreset(Instrument.InstrumentPreset.SoftLead));
            instruments.Add(CreateInstrumentFromPreset(Instrument.InstrumentPreset.Bass));
            instruments.Add(CreateInstrumentFromPreset(Instrument.InstrumentPreset.ChordsPad));
            instruments.Add(CreateInstrumentFromPreset(Instrument.InstrumentPreset.Arpeggio));
        }

    }

    // Called if instrument presets are added to the custom list of instrument
    Instrument CreateInstrumentFromPreset(Instrument.InstrumentPreset preset)
    {
        switch (preset)
        {
            case Instrument.InstrumentPreset.SoftLead: return CreateSoftLead();
            case Instrument.InstrumentPreset.Bass: return CreateBass();
            case Instrument.InstrumentPreset.ChordsPad: return CreateChordsPad();
            case Instrument.InstrumentPreset.Arpeggio: return CreateArpeggio();
            case Instrument.InstrumentPreset.Pluck: return CreatePluckedLead();
            case Instrument.InstrumentPreset.Percu: return CreatePercussivePluck();
            case Instrument.InstrumentPreset.SoftPad: return CreateSoftPad();
            default: return CreateSoftLead();
        }
    }

    // INSTRUMENTS PRESETS

    Instrument CreateSoftLead()
    {
        return new Instrument
        {
            name = "SoftLead",
            bpm = 350f,
            baseAmplitude = 0.65f,
            voices = new List<Voice>
            {
                 new Voice { waveType = Voice.WaveType.Sine, amplitude = 0.15f },
            },
            melodySets = new List<float[]>
            {
                new float[] { 523.25f, 587.33f, 659.25f },  // C5, D5, E5
                new float[] { 392.00f, 440.00f, 493.88f },  // G4, A4, B4
                new float[] { 349.23f, 392.00f, 440.00f },  // F4, G4, A4
                new float[] { 440.00f, 493.88f, 523.25f },  // A4, B4, C5
                new float[] { 349.23f, 392.00f, 440.00f, 493.88f },
                new float[] { 523.25f, 659.25f, 783.99f, 880.00f }, 
                new float[] { 587.33f, 698.46f, 783.99f }, // D5–F5–G5
                new float[] { 659.25f, 739.99f, 880.00f, 987.77f } // E5–F#5–A5–B5
            }
        };
    }

    Instrument CreateBass()
    {
        return new Instrument
        {
            name = "Bass",
            bpm = 300f,
            baseAmplitude = 0.5f,
            voices = new List<Voice>
            {
                new Voice { waveType = Voice.WaveType.Triangle, amplitude = 0.25f }
            },
            melodySets = new List<float[]>
            {
                new float[] { 130.81f, 146.83f, 164.81f }, // C, D, E
                new float[] { 164.81f, 196.00f, 220.00f }, // E, G, A
                new float[] { 110.00f, 130.81f, 164.81f }, // A2, C3, E3
                new float[] { 98.00f, 123.47f, 146.83f },  // G2, B2, D3
                new float[] { 174.61f, 196.00f, 220.00f, 246.94f }, // F3–A3
                new float[] { 130.81f, 155.56f, 174.61f, 196.00f } // C–D–F–G
            }
        };
    }

    Instrument CreateChordsPad()
    {
        return new Instrument
        {
            name = "ChordsPad",
            bpm = 280f,
            baseAmplitude = 0.3f,
            voices = new List<Voice>
            {
                new Voice { waveType = Voice.WaveType.Saw, amplitude = 0.15f },
                new Voice { waveType = Voice.WaveType.Saw, amplitude = 0.15f, detune = 0.01f }
            },
            melodySets = new List<float[]>
            {
                new float[] { 261.63f, 329.63f, 392.00f },
                new float[] { 293.66f, 349.23f, 440.00f },
                new float[] { 329.63f, 392.00f, 493.88f }
            }
        };
    }

    Instrument CreateArpeggio()
    {
        return new Instrument
        {
            name = "Arpeggio",
            bpm = 350f,
            baseAmplitude = 0.2f,
            voices = new List<Voice>
            {
                new Voice { waveType = Voice.WaveType.Square, amplitude = 0.1f }
            },
            melodySets = new List<float[]>
            {
                new float[] { 523.25f, 659.25f, 783.99f },
                new float[] { 440.00f, 554.37f, 659.25f },
                new float[] { 392.00f, 493.88f, 587.33f }
            }
        };
    }

    Instrument CreatePluckedLead()
    {
        return new Instrument
        {
            name = "PluckedLead",
            bpm = 300f,
            baseAmplitude = 0.6f,
            voices = new List<Voice>
        {
            new Voice { waveType = Voice.WaveType.Sine, amplitude = 0.15f },
            new Voice { waveType = Voice.WaveType.Sine, amplitude = 0.1f, detune = 0.005f },
        },
            melodySets = new List<float[]>
        {
            new float[] { 523.25f, 587.33f, 659.25f, 698.46f },
            new float[] { 440.00f, 493.88f, 523.25f, 587.33f }
        }
        };
    }

    Instrument CreateSoftPad()
    {
        return new Instrument
        {
            name = "SoftPad",
            bpm = 120f,
            baseAmplitude = 0.3f,
            voices = new List<Voice>
        {
            new Voice { waveType = Voice.WaveType.Sine, amplitude = 0.05f, detune = -0.005f }
        },
            melodySets = new List<float[]>
        {
            new float[] { 261.63f, 329.63f, 392.00f }, // C major triad
            new float[] { 293.66f, 349.23f, 440.00f }, // D minor
            new float[] { 329.63f, 392.00f, 493.88f }  // E minor
        },
            isBonusInstrument = true,
            isActive = false,
            currentVolume = 0f,
            targetVolume = 0f,
            nextActivationTime = Time.time + Random.Range(10f, 20f),
        };
    }

    Instrument CreatePercussivePluck()
    {
        return new Instrument
        {
            name = "PercussivePluck",
            bpm = 180f,
            baseAmplitude = 0.4f,
            voices = new List<Voice>
        {
            new Voice { waveType = Voice.WaveType.Triangle, amplitude = 0.15f },
            new Voice { waveType = Voice.WaveType.Square, amplitude = 0.1f, detune = 0.01f }
        },
            melodySets = new List<float[]>
        {
            new float[] { 392.00f, 440.00f, 493.88f, 523.25f },
            new float[] { 440.00f, 493.88f, 523.25f, 587.33f }
        },
            isBonusInstrument = true,
        };
    }

    // INSTRUMENTS PRESETS END

    void InitializeInstrument(Instrument inst)
    {
        inst.currentTempo = inst.bpm;
        inst.currentMelodyIndex = 0;
        inst.currentNoteIndex = 0;
        inst.isSilent = false;
        inst.nextTempoChange = 0;
        inst.nextSilenceToggleTime = 0;

        foreach (var v in inst.voices)
        {
            v.currentFreq = inst.melodySets[0][0];
            v.nextNoteTime = Time.time + 60f / inst.currentTempo;
        }
    }

    // Updates instruments and voices each frame (needed for sound and for silence).
    void Update()
    {
        float now = Time.time;
        UpdateGlobalTempoWave();
        UpdateBonusInstruments(now);
        foreach (var inst in instruments)
            UpdateInstrument(inst, now);

        foreach (var inst in instruments)
        {
            if (now >= inst.nextSilenceToggleTime)
            {
                inst.isSilent = !inst.isSilent;

                if (inst.isSilent)
                {
                    float silenceDuration = Random.Range(2f, 4f);
                    inst.nextSilenceToggleTime = now + silenceDuration;
                    inst.targetVolume = 0f; 
                }
                else
                {
                    float nextWait = Random.Range(10f, 15f);
                    inst.nextSilenceToggleTime = now + nextWait;
                    inst.targetVolume = 1f; 
                }
            }
        }
    }
    void UpdateInstrument(Instrument inst, float now)
    {
        inst.currentVolume = Mathf.MoveTowards(inst.currentVolume,inst.targetVolume,Time.deltaTime / inst.fadeSpeed);
        if (inst.nextTempoChange == 0)
            inst.nextTempoChange = now + Random.Range(8f, 15f);

        if (now > inst.nextTempoChange)
        {
            inst.currentTempo = (inst.bpm + Random.Range(-25f, 50f)) * globalTempoMultiplier;
            inst.nextTempoChange = now + Random.Range(8f, 15f);
        }

        if (Random.value < 0.01f)
            inst.nextMelodyChangePending = true;

        foreach (var v in inst.voices)
            UpdateVoice(inst, v, now);
    }

    void UpdateVoice(Instrument inst, Voice v, float now)
    {
        if (now > v.nextNoteTime)
        {
            v.nextNoteTime = now + 60f / inst.currentTempo;
            v.noteChangePending = true;
            v.silencePending = Random.value < 0.1f;
        }
    }

    // Some instrument defined as bonus can can and go through the music - this is their activation and deactivation update
    void UpdateBonusInstruments(float now)
    {
        foreach (var inst in instruments)
        {
            if (!inst.isBonusInstrument) continue;

            if (!inst.isActive && now > inst.nextActivationTime)
            {
                inst.isActive = true;
                inst.targetVolume = 1f; 
                inst.activeDuration = Random.Range(10f, 25f); 
                inst.deactivationTime = now + inst.activeDuration; 
                inst.nextActivationTime = inst.deactivationTime + Random.Range(15f, 30f);
            }
            if (inst.isActive && now > inst.deactivationTime - 2f)
            {
                inst.targetVolume = 0f; 
            }

            if (inst.isActive && now > inst.deactivationTime && inst.currentVolume <= 0.01f)
            {
                inst.isActive = false;
            }
        }
    }

    // End of instruments and voices updates
    void UpdateGlobalTempoWave()
    {
        float now = Time.time;

        if (!tempoEventActive && now > nextTempoEventTime)
        {
            tempoEventActive = true;
            tempoEventDuration = Random.Range(5f, 10f);
            tempoEventTarget = Random.Range(0.6f, 2.5f); 
            nextTempoEventTime = now + Random.Range(20f, 30f);
        }

        if (tempoEventActive)
        {
            globalTempoMultiplier = Mathf.MoveTowards(globalTempoMultiplier, tempoEventTarget, Time.deltaTime * 0.3f);

            if (Mathf.Abs(globalTempoMultiplier - tempoEventTarget) < 0.05f)
            {
                tempoEventTarget = 1f; 
            }

            if (Mathf.Abs(globalTempoMultiplier - 1f) < 0.02f && tempoEventTarget == 1f)
            {
                tempoEventActive = false;
            }
        }
    }

    //Generate sample from melodySets while accounting for silence/detune/amplitude. It is then filtered by the predefined WaveType before being send to OnAudioFilterRead function.
    float GenerateSample()
    {
        float mixed = 0f;

        foreach (var inst in instruments)
        {
            if (inst.isSilent || (inst.isBonusInstrument && !inst.isActive)) 
                continue;

            foreach (var v in inst.voices)
            {
                if (v.noteChangePending)
                {
                    v.noteChangePending = false;
                    if (v.silencePending) v.targetValue = 0f;
                    else
                    {
                        if (inst.nextMelodyChangePending)
                        {
                            inst.nextMelodyChangePending = false;
                            if(inst.melodySets.Count > 0)
                                inst.currentMelodyIndex = (inst.currentMelodyIndex + 1) % inst.melodySets.Count;
                            else
                                inst.currentMelodyIndex = (inst.currentMelodyIndex + 1) % 3;
                        }

                        int melodyIndex = Mathf.Clamp(inst.currentMelodyIndex, 0, inst.melodySets.Count - 1);
                        float[] currentMelody = inst.melodySets[melodyIndex];

                        inst.currentNoteIndex = (inst.currentNoteIndex + 1) % currentMelody.Length;
                        int noteIndex = Mathf.Clamp(inst.currentNoteIndex, 0, currentMelody.Length - 1);

                        float freq = currentMelody[noteIndex];
                        v.currentFreq = freq * (1f + v.detune);
                        v.targetValue = v.amplitude;
                    }
                }

                v.currentValue += (v.targetValue - v.currentValue) * v.fade;
                v.phase += 2f * Mathf.PI * v.currentFreq / sampleRate;
                if (v.phase > Mathf.PI * 2f) v.phase -= Mathf.PI * 2f;
                mixed += GenerateWave(v.waveType, v.phase) * v.currentValue * inst.baseAmplitude * inst.currentVolume;
            }
        }

        return mixed;
    }

    float GenerateWave(Voice.WaveType type, float phase)
    {
        switch (type)
        {
            case Voice.WaveType.Sine: return Mathf.Sin(phase);
            case Voice.WaveType.Triangle: return Mathf.PingPong(phase / Mathf.PI, 1f) * 2f - 1f;
            case Voice.WaveType.Square: return Mathf.Sign(Mathf.Sin(phase));
            //A bit dissonant to avoid/rework
            case Voice.WaveType.Saw: return 2f * (phase / (2f * Mathf.PI)) - 1f;
            default: return 0f;
        }
    }

    //Use OnAudioFilterRead function to send data to the playing audio source 
    void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; i < data.Length; i += channels)
        {
            float sample = GenerateSample();
            for (int c = 0; c < channels; c++)
                data[i + c] = sample;
        }
    }

}
