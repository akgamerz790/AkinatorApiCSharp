using System;
using System.Collections;
using System.Collections.Generic;

namespace ComradeGuessCore
{
    public static class DatabaseAPI
    {
        public class QuestionDB
        {
            public static string? _Question { get; set; }
        }
        public static void CharacterDB() { 

        }
    }
}

public class Person
{
    public string? Name { get; set; } // Compiler generates the private backing field
    public int? Age { get; set; }
}
