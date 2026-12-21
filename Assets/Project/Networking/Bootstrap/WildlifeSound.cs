using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class ReserveWildlifeHabitat
    {
        private readonly AudioSource[] voices = new AudioSource[6];
        private readonly AudioClip[] calls = new AudioClip[5];
        private readonly System.Collections.Generic.List<AudioClip> synthesized = new();
        private Vector3 noise, previousObserver;
        private float noiseUntil, noiseRadius, runningUntil;
        internal bool Running => Time.time < runningUntil;

        private void Update()
        {
            var p = ObserverPosition;
            float speed = Vector3.ProjectOnPlane(p-previousObserver,Vector3.up).magnitude / Mathf.Max(.001f,Time.deltaTime);
            if (speed > 4.2f && speed < 15f) runningUntil = Time.time+.7f;
            previousObserver = p;
        }

        public void ReportNoise(Vector3 position,float radius)
        {
            noise = position;
            noiseRadius = radius;
            noiseUntil = Time.time+3f;
        }

        internal bool Heard(Vector3 point,out Vector3 direction)
        {
            direction = point-noise;
            return Time.time < noiseUntil && direction.sqrMagnitude < noiseRadius*noiseRadius;
        }

        private void PrepareCalls()
        {
            for (int i=0;i<voices.Length;i++)
            {
                var source = new GameObject("Wildlife voice").AddComponent<AudioSource>();
                WatchAudio.Route(source, Bus.Ambient);
                source.transform.SetParent(transform,false);
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.maxDistance = 58;
                source.dopplerLevel = 0;
                voices[i] = source;
            }
            var ambience = FindAnyObjectByType<ReserveAmbience>();
            var rng = new System.Random(445);
            const int rate = 22050;
            float[] frequency = {510,390,3250,2080,120};
            for (int i=0;i<calls.Length;i++)
            {
                if (ambience && ambience.BirdRecording(i) is AudioClip recording)
                {
                    calls[i] = recording;
                    continue;
                }
                var samples = new float[(int)(rate*(i==1?.78f:.48f))];
                float phase = 0;
                for (int j=0;j<samples.Length;j++)
                {
                    float t = (float)j/samples.Length;
                    float u = i==2 ? Mathf.Repeat(t*3,1) : t;
                    float env = Mathf.Sin(u*Mathf.PI);
                    phase += 2*Mathf.PI*frequency[i]*(1+.14f*env-.11f*u)/rate;
                    float rasp = (float)rng.NextDouble()*2-1;
                    float signal = Mathf.Sin(phase)+.19f*Mathf.Sin(phase*2);
                    if (i==0) signal = signal*.57f+.24f*Mathf.Sin(phase*3)+.16f*rasp;
                    if (i==4) signal = .78f*rasp+.2f*signal;
                    samples[j] = env*env*signal*.58f;
                }
                calls[i] = AudioClip.Create("Wildlife call "+i,samples.Length,1,rate,false);
                synthesized.Add(calls[i]);
                calls[i].SetData(samples,0);
            }
        }

        internal void Call(Vector3 point,int index,float pitch)
        {
            if ((point-ObserverPosition).sqrMagnitude > 58*58) return;
            foreach (var source in voices)
            {
                if (!source || source.isPlaying) continue;
                source.transform.position = point;
                source.pitch = pitch;
                source.volume = index==2 ? .074f : .15f;
                source.clip = calls[index];
                source.Play();
                return;
            }
        }
    }
}
