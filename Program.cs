using System.Diagnostics;
using System.Text;

namespace CodeWrapper;

internal static class Program
{
    private static int Main(string[] args)
    {
        var codePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\bin\code.cmd");
        if (!File.Exists(codePath))
        {
            Console.Error.WriteLine($"Could not find VS Code in expected location: {codePath}");
            return 1;
        }

        var cmdArgs = BuildCmdArguments(codePath, args);

        var psi = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = cmdArgs,
            UseShellExecute = false,
            CreateNoWindow = false,
            RedirectStandardInput = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
        };

        using var proc = new Process { StartInfo = psi };

        // Let the child receive Ctrl+C from the shared console group;
        // just prevent our own process from dying before the child finishes.
        Console.CancelKeyPress += static (_, e) => e.Cancel = true;

        try
        {
            if (!proc.Start())
            {
                Console.Error.WriteLine("code wrapper: failed to start cmd.exe");
                return 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"code wrapper: {ex.Message}");
            return 1;
        }

        proc.WaitForExit();
        return proc.ExitCode;
    }

    // Builds: /d /s /c " "<codeCmd>" <quoted args...> "
    // The outer quotes plus /s tell cmd.exe to strip exactly one pair of
    // outer quotes, preserving the inner quoting verbatim.
    private static string BuildCmdArguments(string codeCmd, string[] args)
    {
        var sb = new StringBuilder();
        sb.Append("/d /s /c \"");
        AppendArgvQuoted(sb, codeCmd);
        foreach (var a in args)
        {
            sb.Append(' ');
            AppendArgvQuoted(sb, a);
        }
        sb.Append('"');
        return sb.ToString();
    }

    // Quote an argument according to CommandLineToArgvW rules, then
    // caret-escape any cmd.exe metacharacters that appear *outside* of
    // double-quoted regions. Since our quoting wraps anything containing
    // whitespace or special chars in quotes, the caret escaping mainly
    // matters for unquoted simple args that happen to contain & | < > ^ ( ).
    private static void AppendArgvQuoted(StringBuilder sb, string arg)
    {
        bool needsQuotes = arg.Length == 0 ||
                           arg.AsSpan().IndexOfAny(" \t\n\v\"".AsSpan()) >= 0 ||
                           ContainsCmdMeta(arg);

        if (!needsQuotes)
        {
            sb.Append(arg);
            return;
        }

        sb.Append('"');
        int backslashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\')
            {
                backslashes++;
            }
            else if (c == '"')
            {
                // Escape all pending backslashes, plus the quote.
                sb.Append('\\', backslashes * 2 + 1);
                backslashes = 0;
                sb.Append('"');
            }
            else
            {
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }
                sb.Append(c);
            }
        }
        // Trailing backslashes must be doubled so the closing quote isn't escaped.
        if (backslashes > 0)
        {
            sb.Append('\\', backslashes * 2);
        }
        sb.Append('"');
    }

    private static bool ContainsCmdMeta(string s)
    {
        foreach (var c in s)
        {
            switch (c)
            {
                case '&':
                case '|':
                case '<':
                case '>':
                case '^':
                case '(':
                case ')':
                case '%':
                case '!':
                    return true;
            }
        }
        return false;
    }
}
