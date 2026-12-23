using System;
using System.Runtime.InteropServices;

namespace DbSharpApplication;

internal static class Program
{
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(uint processId);

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            var app = new App();
            app.InitializeComponent();
            return app.Run();
        }

        // WinExe has no console of its own. Attach before Console initializes its streams.
        AttachConsole(uint.MaxValue);
        return CommandLine.Run(args);
    }
}
