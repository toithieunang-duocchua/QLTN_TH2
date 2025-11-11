using System;
using System.Reflection;

namespace SetupShellProbe
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                var loginForm = new QLTN.Forms.LoginForm();
                MethodInfo setupShell = typeof(QLTN.Forms.LoginForm).GetMethod("SetupShell", BindingFlags.NonPublic | BindingFlags.Instance);
                if (setupShell != null)
                {
                    setupShell.Invoke(loginForm, null);
                }
                Console.WriteLine("LoginForm.SetupShell completed.");

                var registerForm = new QLTN.Forms.FormRegister();
                Console.WriteLine("FormRegister constructed successfully.");

                var forgotForm = new QLTN.Forms.FormForgotPassword();
                Console.WriteLine("FormForgotPassword constructed successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }
    }
}
