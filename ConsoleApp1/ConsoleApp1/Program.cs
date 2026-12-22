using System.Text;

namespace ConsoleApp1
{
    internal class Program
    {
        static void Main()
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            var application = new ConsoleApplication(
                Console.In,
                Console.Out,
                Directory.GetCurrentDirectory());

            application.Run();
        }
    }
}
