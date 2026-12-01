using System;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Threading;

[assembly: AssemblyTitle("잔향 전용 서버")]
[assembly: AssemblyProduct("잔향")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyInformationalVersion("2.0.0")]
namespace Janhyang
{
    public static class DedicatedMain
    {
        static volatile bool running = true;
        static X509Certificate2 Certificate(string id)
        {
            string clean = id.Replace(" ", "");
            foreach (StoreLocation location in new StoreLocation[]
            {
                StoreLocation.CurrentUser,
                StoreLocation.LocalMachine
            }

            )
                using (var store = new X509Store(StoreName.My, location))
                {
                    store.Open(OpenFlags.ReadOnly);
                    foreach (var item in store.Certificates.Find(X509FindType.FindByThumbprint, clean, false))
                        if (item.HasPrivateKey && item.NotAfter > DateTime.Now)
                            return item;
                }

            throw new ArgumentException("개인 키가 있는 유효한 인증서를 찾을 수 없습니다.");
        }

        public static int Main(string[] args)
        {
            int port = Wire.InternetPort;
            IPAddress bind = IPAddress.Any;
            X509Certificate2 cert = null;
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string option = args[i];
                    if (option == "--help")
                    {
                        Console.WriteLine("잔향 서버.exe [--port 39468] [--bind 0.0.0.0] [--cert 인증서지문]");
                        return 0;
                    }

                    if (++i >= args.Length)
                        throw new ArgumentException("옵션 값이 필요합니다.");
                    if (option == "--port" && int.TryParse(args[i], out port) && port >= 0 && port <= 65535)
                        continue;
                    if (option == "--bind" && IPAddress.TryParse(args[i], out bind))
                        continue;
                    if (option == "--cert")
                    {
                        cert = Certificate(args[i]);
                        continue;
                    }

                    throw new ArgumentException("지원하지 않는 옵션 또는 값입니다. --help 로 확인하세요.");
                }

                using (var server = new RoomService(bind, port, cert))
                {
                    Console.WriteLine("JANHYANG READY " + server.Port);
                    Console.WriteLine("서버 주소  " + (cert == null ? "tcp://" : "tls://") + (bind.Equals(IPAddress.Any) ? Session.Address() : bind.ToString()) + ":" + server.Port);
                    Console.WriteLine("방은 게임의 코드 대전에서 만듭니다. 종료하려면 quit 또는 Ctrl+C를 입력하세요.");
                    Console.CancelKeyPress += delegate (object sender, ConsoleCancelEventArgs e)
                    {
                        e.Cancel = true;
                        running = false;
                    };
                    var input = new Thread(delegate ()
                    {
                        try
                        {
                            string line;
                            while (running && (line = Console.ReadLine()) != null)
                                if (line.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
                                {
                                    running = false;
                                    return;
                                }
                        }
                        catch (System.IO.IOException)
                        {
                        }
                    });
                    input.IsBackground = true;
                    input.Start();
                    var clock = Stopwatch.StartNew();
                    double previous = clock.Elapsed.TotalSeconds;
                    while (running)
                    {
                        double now = clock.Elapsed.TotalSeconds;
                        server.Update((float)(now - previous));
                        previous = now;
                        Thread.Sleep(5);
                    }
                }

                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
            finally
            {
                if (cert != null)
                    cert.Dispose();
            }
        }
    }
}
