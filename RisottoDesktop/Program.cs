using RisottoDesktop.Infrastructure;

namespace RisottoDesktop;

class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationBootstrapper.Run();
    }
}