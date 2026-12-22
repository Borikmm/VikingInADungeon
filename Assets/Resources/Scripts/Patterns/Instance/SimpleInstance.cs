using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Patterns.SimpleInstance
{
    /// <summary>
    /// Такой же синглтон, только без наследования от монобеха
    /// </summary>
    public abstract class Singleton
    {
        public static Singleton Instance;

        public Singleton()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }
    }
}
