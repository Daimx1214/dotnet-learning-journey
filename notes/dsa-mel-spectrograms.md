# Mel Spectrograms

A mel spectrogram is a time-frequency representation of audio that warps the frequency axis onto the mel scale, a perceptual scale that matches how human hearing resolves pitch. It is the standard input representation for speech recognition and many audio classification models, because it keeps fine detail where hearing is sensitive (low frequencies) and compresses detail where hearing is coarse (high frequencies).

## How It Works

- The waveform is cut into short overlapping frames, and a short-time Fourier transform (STFT) is computed for each frame, giving energy per frequency bin over time.
- Each frame's power spectrum is passed through a bank of triangular mel filters. The filters are narrow and densely spaced at low frequencies and wide and sparse at high frequencies.
- The mel scale itself is `mel(f) = 2595 * log10(1 + f / 700)`, with `f` in hertz. Filters are spaced evenly on this scale, then mapped back to hertz to build the triangles.
- The filter outputs are summed per filter, giving one energy value per mel band per frame (commonly 80 bands for speech models).
- A logarithm is applied to the energies, `log(mel energy)`, which compresses the dynamic range in a way that also matches perception, since loudness is roughly logarithmic.
- The result is a 2D grid, time on one axis and mel band on the other, which convolutional or transformer models can consume much like an image.

Variants such as MFCCs go one step further and apply a discrete cosine transform to the log mel energies, decorrelating the bands; modern neural models usually skip that step and learn from the log mel spectrogram directly.

## Worked Example

Convert two frequencies to the mel scale with `mel(f) = 2595 * log10(1 + f / 700)`:

- `f = 1000 Hz`: `1 + 1000/700 = 2.4286`, `log10(2.4286) = 0.3853`, so `mel = 2595 * 0.3853 = 1000.0` mel (the scale is anchored so that 1000 Hz is about 1000 mel).
- `f = 8000 Hz`: `1 + 8000/700 = 12.4286`, `log10(12.4286) = 1.0944`, so `mel = 2595 * 1.0944 = 2840.0` mel.
- For comparison, `f = 500 Hz` gives about `607.4` mel and `f = 4000 Hz` gives about `2146.1` mel.

Notice the compression: going from 1000 Hz to 8000 Hz is an eightfold increase in frequency but less than a threefold increase on the mel scale, which is why high frequencies get fewer, wider filters.

Frame sizes for 16 kHz audio, a common speech sample rate:

- A 25 ms window is `16000 * 0.025 = 400` samples.
- A 10 ms hop (step between frames) is `16000 * 0.01 = 160` samples, giving 100 frames per second.
- One second of audio therefore yields about `floor((16000 - 400) / 160) + 1 = 98` frames with these settings (padding choices can change the exact count).

## Code Sketch

```csharp
// Hertz to mel, and the inverse mapping.
double HzToMel(double f) => 2595.0 * Math.Log10(1.0 + f / 700.0);
double MelToHz(double m) => 700.0 * (Math.Pow(10.0, m / 2595.0) - 1.0);

Console.WriteLine(HzToMel(1000).ToString("F1")); // 1000.0
Console.WriteLine(HzToMel(8000).ToString("F1")); // 2840.0
Console.WriteLine(MelToHz(1000).ToString("F1")); // 1000.0

// Frame geometry at 16 kHz: 25 ms window, 10 ms hop.
int window = (int)(16000 * 0.025); // 400 samples
int hop = (int)(16000 * 0.010);    // 160 samples
```

A full implementation adds the STFT, builds triangular filters between mel-spaced centre frequencies using `MelToHz`, multiplies them with the power spectrum, and takes the log.

## Key Takeaways

- The mel scale `2595 * log10(1 + f/700)` warps frequency to match human pitch perception.
- A mel spectrogram is STFT, then mel filterbank, then log, producing a time-by-band grid.
- At 16 kHz, 25 ms windows (400 samples) with a 10 ms hop (160 samples) are a standard speech setup.
- The log step compresses dynamic range and makes the representation easier for models to learn from.
