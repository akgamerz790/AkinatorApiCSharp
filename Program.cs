using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TestAPI
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            var knowledge = KnowledgeStore.Load(Path.Combine(AppContext.BaseDirectory, "AkinatorData", "comrade-knowledge.json"));
            Console.WriteLine("Comrade Guess Akinator");
            Console.WriteLine("I will ask a handful of yes/no questions and try to guess what you are thinking of.");

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("Think of a person, place or thing.");
                Console.Write("Press Enter when ready (or type q to quit): ");
                var readyInput = Console.ReadLine()?.Trim();
                if (string.Equals(readyInput, "q", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                PlayRound(knowledge);

                var playAgain = AskYesNo("Play again", allowSkip: false);
                if (playAgain != true)
                {
                    break;
                }
            }

            Console.WriteLine("Thanks for playing! Knowledge saved to:");
            Console.WriteLine($"  {knowledge.JsonFilePath}");
        }

        private static void PlayRound(KnowledgeStore knowledge)
        {
            var remaining = knowledge.Items.ToList();
            var usedQuestions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var allQuestions = knowledge.GetQuestions().ToList();

            foreach (var question in allQuestions)
            {
                if (remaining.Count <= 1)
                {
                    break;
                }

                if (usedQuestions.Contains(question))
                {
                    continue;
                }

                var answer = AskYesNo(question, allowSkip: true);
                if (answer is null)
                {
                    continue;
                }

                usedQuestions.Add(question);
                remaining = remaining
                    .Where(item => item.Traits.TryGetValue(question, out var traitMatch) ? traitMatch == answer : true)
                    .ToList();
            }

            var candidate = remaining.FirstOrDefault();
            if (candidate is not null)
            {
                var guessed = AskYesNo($"Is it {candidate.Name}?", allowSkip: false);
                if (guessed == true)
                {
                    Console.WriteLine("Victory! Glad I guessed it.");
                    return;
                }
            }

            TeachNewThing(knowledge, candidate);
        }

        private static void TeachNewThing(KnowledgeStore knowledge, AkinatorItem? failedGuess)
        {
            var newThing = PromptForNonEmpty("I give up. What were you thinking of?");
            var context = failedGuess is null ? "others" : failedGuess.Name;
            var distinguishingQuestion = PromptForNonEmpty($"Give me a yes/no question that separates {newThing} from {context}.");
            var answerForNewThing = AskYesNo($"What would the answer be for {newThing}?", allowSkip: false);

            var storedAnswer = answerForNewThing ?? true;
            var entry = new AkinatorItem
            {
                Name = newThing,
                Traits = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    [distinguishingQuestion] = storedAnswer
                }
            };

            knowledge.Items.Add(entry);

            if (failedGuess is not null && !failedGuess.Traits.ContainsKey(distinguishingQuestion))
            {
                failedGuess.Traits[distinguishingQuestion] = !storedAnswer;
            }

            knowledge.Save();
            Console.WriteLine("Got it - I will remember that for next time.");
        }

        private static string PromptForNonEmpty(string prompt)
        {
            while (true)
            {
                Console.Write($"{prompt} ");
                var response = Console.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(response))
                {
                    return response;
                }

                Console.WriteLine("Please enter at least one character.");
            }
        }

        private static bool? AskYesNo(string prompt, bool allowSkip)
        {
            var suffix = allowSkip ? "[y/n/skip]" : "[y/n]";
            while (true)
            {
                Console.Write($"{prompt} {suffix}: ");
                var response = Console.ReadLine()?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(response))
                {
                    if (allowSkip)
                    {
                        return null;
                    }

                    Console.WriteLine("Please reply with y or n.");
                    continue;
                }

                if (response is "y" or "yes")
                {
                    return true;
                }

                if (response is "n" or "no")
                {
                    return false;
                }

                if (allowSkip && (response == "skip" || response == "maybe"))
                {
                    return null;
                }

                Console.WriteLine("Type y or n (or skip if allowed).");
            }
        }
    }

    internal sealed class KnowledgeStore
    {
        [JsonIgnore]
        public string JsonFilePath { get; private set; } = string.Empty;

        [JsonInclude]
        public List<AkinatorItem> Items { get; set; } = new();

        public IEnumerable<string> GetQuestions()
        {
            return Items
                .SelectMany(item => item.Traits.Keys)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(q => q, StringComparer.OrdinalIgnoreCase);
        }

        public static KnowledgeStore Load(string path)
        {
            if (File.Exists(path))
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var raw = File.ReadAllText(path);
                var deserialized = JsonSerializer.Deserialize<KnowledgeStore>(raw, options);
                if (deserialized is not null)
                {
                    deserialized.JsonFilePath = path;
                    return deserialized;
                }
            }

            var store = new KnowledgeStore();
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            store.Items.AddRange(DefaultItems());
            store.JsonFilePath = path;
            store.Save();
            return store;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(JsonFilePath))
            {
                throw new InvalidOperationException("No destination path to save the knowledge database.");
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var json = JsonSerializer.Serialize(this, options);
            Directory.CreateDirectory(Path.GetDirectoryName(JsonFilePath) ?? ".");
            File.WriteAllText(JsonFilePath, json);
        }

        private static IEnumerable<AkinatorItem> DefaultItems()
        {
            yield return new AkinatorItem
            {
                Name = "Iron Man",
                Traits = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Is a superhero"] = true,
                    ["Is a real person"] = false,
                    ["Wears a metallic suit"] = true
                }
            };

            yield return new AkinatorItem
            {
                Name = "Banana",
                Traits = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Is edible"] = true,
                    ["Is a fruit"] = true,
                    ["Can fly"] = false
                }
            };

            yield return new AkinatorItem
            {
                Name = "The Eiffel Tower",
                Traits = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Is a structure"] = true,
                    ["Is located in Europe"] = true,
                    ["Is alive"] = false
                }
            };
        }
    }

    internal sealed class AkinatorItem
    {
        public string Name { get; set; } = string.Empty;
        public Dictionary<string, bool> Traits { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
