using System;

namespace Emu {

    public class CommandLineArguments {

        public string GetEnv(string env) {
            string result = null;
            // Get the commandline arguments
            string[] args = Environment.GetCommandLineArgs();
    
            if (args.Length > 1)
            {
                foreach(string arg in args) {
                    if (arg.StartsWith("-" + env))
                    {
                        result = arg.Substring(env.Length + 2);
                        break;
                    }
                }
            }

            return result;
        }

    }

}
