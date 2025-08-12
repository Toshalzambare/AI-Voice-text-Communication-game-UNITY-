// Copyright (c) 2012-2019, Calvin Rien
// More info: https://github.com/deadlyfingers/UnityWav
// This is a single-file version of the UnityWav library.

using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class SaveWav
{
    const int HEADER_SIZE = 44;

    public static byte[] Save(string filename, AudioClip clip)
    {
        if (!filename.ToLower().EndsWith(".wav"))
        {
            filename += ".wav";
        }

        var filepath = Path.Combine(Application.persistentDataPath, filename);

        using (var fileStream = new FileStream(filepath, FileMode.Create))
        {
            byte[] buffer = GetWavBytes(clip);
            fileStream.Write(buffer, 0, buffer.Length);
            return buffer;
        }
    }

    public static byte[] GetWavBytes(AudioClip clip)
    {
        using (var memoryStream = new MemoryStream())
        {
            // Write the header
            memoryStream.Write(new byte[HEADER_SIZE], 0, HEADER_SIZE);

            // Write the audio data
            float[] samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);
            short[] intData = new short[samples.Length];
            byte[] bytesData = new byte[samples.Length * 2];

            float rescaleFactor = 32767;
            for (int i = 0; i < samples.Length; i++)
            {
                intData[i] = (short)(samples[i] * rescaleFactor);
            }
            Buffer.BlockCopy(intData, 0, bytesData, 0, bytesData.Length);
            memoryStream.Write(bytesData, 0, bytesData.Length);

            // Go back and write the correct header
            memoryStream.Seek(0, SeekOrigin.Begin);
            WriteHeader(memoryStream, clip);

            return memoryStream.ToArray();
        }
    }

    private static void WriteHeader(MemoryStream stream, AudioClip clip)
    {
        var hz = clip.frequency;
        var channels = clip.channels;
        var samples = clip.samples;

        stream.Write(Encoding.UTF8.GetBytes("RIFF"), 0, 4);
        stream.Write(BitConverter.GetBytes(stream.Length - 8), 0, 4);
        stream.Write(Encoding.UTF8.GetBytes("WAVE"), 0, 4);
        stream.Write(Encoding.UTF8.GetBytes("fmt "), 0, 4);
        stream.Write(BitConverter.GetBytes(16), 0, 4); // Sub-chunk size
        stream.Write(BitConverter.GetBytes((ushort)1), 0, 2); // Audio format (1 for PCM)
        stream.Write(BitConverter.GetBytes(channels), 0, 2);
        stream.Write(BitConverter.GetBytes(hz), 0, 4);
        stream.Write(BitConverter.GetBytes(hz * channels * 2), 0, 4); // Byte rate
        stream.Write(BitConverter.GetBytes((ushort)(channels * 2)), 0, 2); // Block align
        stream.Write(BitConverter.GetBytes((ushort)16), 0, 2); // Bits per sample
        stream.Write(Encoding.UTF8.GetBytes("data"), 0, 4);
        stream.Write(BitConverter.GetBytes(samples * channels * 2), 0, 4); // Data chunk size
    }
}