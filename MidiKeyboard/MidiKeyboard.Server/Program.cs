using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using NAudio.Wave;

namespace MidiKeyboard.Server
{
    internal class Program
    {
        private static SynthEngine synth = new SynthEngine();

        static void Main(string[] args)
        {
            Console.Title = "MidiKeyboard.Server";

            WaveOutEvent output = new WaveOutEvent();
            output.Init(synth);
            output.Play();

            TcpListener listener = new TcpListener(IPAddress.Loopback, 5000);
            listener.Start();

            Console.WriteLine("MidiKeyboard.Server started.");
            Console.WriteLine("Listening on 127.0.0.1:5000");
            Console.WriteLine("Commands: ON 60, OFF 60, WAVE saw, VOL 0.35");

            while (true)
            {
                TcpClient client = listener.AcceptTcpClient();
                Console.WriteLine("Client connected.");

                Task.Run(() => HandleClient(client));
            }
        }

        private static void HandleClient(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader = new StreamReader(stream))
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        HandleCommand(line.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Client error: " + ex.Message);
            }

            Console.WriteLine("Client disconnected.");
        }

        private static void HandleCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                return;
            }

            Console.WriteLine(command);

            string[] parts = command.Split(' ');

            if (parts.Length < 2)
            {
                return;
            }

            string cmd = parts[0].ToUpperInvariant();
            string arg = parts[1];

            if (cmd == "ON")
            {
                int note;
                if (int.TryParse(arg, out note))
                {
                    synth.NoteOn(note);
                }
            }
            else if (cmd == "OFF")
            {
                int note;
                if (int.TryParse(arg, out note))
                {
                    synth.NoteOff(note);
                }
            }
            else if (cmd == "WAVE" || cmd == "PRESET")
            {
                synth.Preset = arg.ToLowerInvariant();
                Console.WriteLine("Preset = " + synth.Preset);
            }
            else if (cmd == "VOL")
            {
                float vol;
                if (float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out vol))
                {
                    synth.Volume = vol;
                    Console.WriteLine("Volume = " + synth.Volume);
                }
            }
            else if (cmd == "ATTACK")
            {
                float attack;
                if (float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out attack))
                {
                    synth.AttackSeconds = attack;
                    Console.WriteLine("Attack = " + synth.AttackSeconds);
                }
            }
            else if (cmd == "RELEASE")
            {
                float release;
                if (float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out release))
                {
                    synth.ReleaseSeconds = release;
                    Console.WriteLine("Release = " + synth.ReleaseSeconds);
                }
            }
        }
    }
}