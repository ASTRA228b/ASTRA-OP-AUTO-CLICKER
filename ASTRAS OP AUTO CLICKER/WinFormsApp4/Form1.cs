using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinFormsApp4
{
    public class Form1 : Form
    {
        // Win32 SendInput
        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public MOUSEKEYBDHARDWAREINPUT mkhi; }
        [StructLayout(LayoutKind.Explicit)]
        struct MOUSEKEYBDHARDWAREINPUT { [FieldOffset(0)] public MOUSEINPUT mi; }
        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

        const uint INPUT_MOUSE = 0;
        const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        const uint MOUSEEVENTF_LEFTUP = 0x0004;
        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        // UI
        private NumericUpDown cpsInput;
        private Button startBtn;
        private Button stopBtn;
        private Label statusLabel;

        // Control loop
        private CancellationTokenSource cts;
        private const int MAX_CPS_CAP = 10000;

        public Form1()
        {
            BuildUi();
        }

        private void BuildUi()
        {
            this.Text = "ASTRAS OP AUTO CLICKER";
            this.Width = 420;
            this.Height = 180;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            var cpsLabel = new Label { Text = "Clicks per second:", Left = 20, Top = 20, AutoSize = true };
            this.Controls.Add(cpsLabel);

            cpsInput = new NumericUpDown { Left = 160, Top = 16, Width = 120, Minimum = 1, Maximum = MAX_CPS_CAP, Value = 10 };
            this.Controls.Add(cpsInput);

            startBtn = new Button { Text = "Start", Left = 20, Top = 60, Width = 120 };
            startBtn.Click += StartBtn_Click;
            this.Controls.Add(startBtn);

            stopBtn = new Button { Text = "Stop", Left = 160, Top = 60, Width = 120, Enabled = false };
            stopBtn.Click += StopBtn_Click;
            this.Controls.Add(stopBtn);

            statusLabel = new Label { Text = "Status: idle", Left = 20, Top = 100, AutoSize = true };
            this.Controls.Add(statusLabel);
        }

        private void StartBtn_Click(object sender, EventArgs e)
        {
            int cps = (int)cpsInput.Value;
            if (cps > MAX_CPS_CAP) cps = MAX_CPS_CAP;

            cts = new CancellationTokenSource();
            startBtn.Enabled = false;
            stopBtn.Enabled = true;
            cpsInput.Enabled = false;
            statusLabel.Text = $"Status: clicking at {cps} CPS";

            _ = ClickLoopAsync(cps, cts.Token);
        }

        private void StopBtn_Click(object sender, EventArgs e) => StopClicking();

        private void StopClicking()
        {
            try { cts?.Cancel(); } catch { }
            startBtn.Enabled = true;
            stopBtn.Enabled = false;
            cpsInput.Enabled = true;
            statusLabel.Text = "Status: idle";
        }

        private async Task ClickLoopAsync(int cps, CancellationToken token)
        {
            double intervalMs = 1000.0 / cps;
            var sw = Stopwatch.StartNew();
            double nextTick = 0;

            await Task.Delay(10);

            try
            {
                while (!token.IsCancellationRequested)
                {
                    double now = sw.Elapsed.TotalMilliseconds;
                    if (now >= nextTick)
                    {
                        DoLeftClick();
                        nextTick += intervalMs;
                    }
                    else
                    {
                        int wait = (int)Math.Max(0, Math.Floor(nextTick - now));
                        if (wait > 0) await Task.Delay(wait, token);
                        else await Task.Yield();
                    }
                }
            }
            catch (TaskCanceledException) { }
            finally { StopClicking(); }
        }

        private static void DoLeftClick()
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].mkhi.mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN };
            inputs[1].type = INPUT_MOUSE;
            inputs[1].mkhi.mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
