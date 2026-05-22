public partial class VivunityApp
{
    private async Task SeedDemoHackathonAsync(Guid ownerId)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;

            var hack = new Hackathon
            {
                Name = "Ikon AI Hackathon 2026",
                Slug = "ikon-ai-2026",
                TagLine = "Build the future of AI-native apps in 48 hours",
                StartDate = now.AddDays(14),
                EndDate = now.AddDays(16),
                Location = "Helsinki + Remote",
                PrimaryColor = "#7e56d8",
                MinTeamSize = 2,
                MaxTeamSize = 5,
                IsActive = true,
                Status = "Active",
                Content = new HackathonContent
                {
                    DescriptionMd = "Join 200+ developers, designers, and product thinkers for a weekend of building AI-native applications. Whether you're new to LLMs or shipping them to production, there's a track for you. Meet teammates through our AI matching, get help from our organiser co-pilot, and submit projects scored by both AI and human judges.",
                    RulesMd = "Teams of 2-5 people.\nCode written during the event only.\nUse of pre-trained models and open-source libraries is encouraged.\nSubmissions must include source code, a live demo, and a 2-minute video.\nBe kind. Harassment will not be tolerated.",
                    Schedule =
                    [
                        new() { Time = "Fri 17:00", Title = "Opening ceremony", Description = "Keynote, theme reveal, judging criteria walkthrough", Location = "Main hall" },
                        new() { Time = "Fri 18:00", Title = "Team formation mixer", Description = "Meet your AI-matched teammates", Location = "Lounge" },
                        new() { Time = "Fri 19:00", Title = "Hacking starts", Description = "Kickoff dinner served", Location = "Everywhere" },
                        new() { Time = "Sat 10:00", Title = "Workshop: Prompt engineering for agents", Description = "Hands-on session with Anthropic's Claude API", Location = "Workshop room A" },
                        new() { Time = "Sat 14:00", Title = "Workshop: Production-grade RAG", Description = "Vector DBs, chunking strategies, reranking", Location = "Workshop room B" },
                        new() { Time = "Sat 18:00", Title = "Community dinner + demos", Description = "Share what you've built so far", Location = "Main hall" },
                        new() { Time = "Sun 12:00", Title = "Submission deadline", Description = "All submissions must be in the system by noon", Location = "Online" },
                        new() { Time = "Sun 14:00", Title = "Judging begins", Description = "Live pitches + AI pre-scored review", Location = "Main hall" },
                        new() { Time = "Sun 17:00", Title = "Awards ceremony", Description = "Winners announced across all tracks", Location = "Main hall" }
                    ],
                    Tracks =
                    [
                        new()
                        {
                            Name = "Developer Tools",
                            Description = "Build tools that make other developers faster, happier, or smarter",
                            Challenges =
                            [
                                new() { Name = "AI code reviewer", Description = "Review pull requests with context-aware suggestions", SponsorName = "GitHub" },
                                new() { Name = "Runtime observability", Description = "Real-time tracing for LLM-powered apps", SponsorName = "Datadog" }
                            ]
                        },
                        new()
                        {
                            Name = "Creative AI",
                            Description = "Applications that help humans create — writing, art, music, video",
                            Challenges =
                            [
                                new() { Name = "Multimodal storyteller", Description = "Generate a children's book with consistent characters across 10 scenes", SponsorName = "Anthropic" },
                                new() { Name = "Live collaboration", Description = "Real-time AI co-writing for fiction authors", SponsorName = "Notion" }
                            ]
                        },
                        new()
                        {
                            Name = "Agents & Automation",
                            Description = "LLM agents that take actions in the real world",
                            Challenges =
                            [
                                new() { Name = "Research agent", Description = "Autonomously gather and synthesize web research on a topic", SponsorName = "OpenAI" }
                            ]
                        }
                    ],
                    Prizes =
                    [
                        new() { Name = "Grand Prize", Description = "Best overall submission across all tracks", Value = "\u20ac10,000", Category = "Overall" },
                        new() { Name = "Best Developer Tool", Description = "Most useful tool for other developers", Value = "\u20ac3,000", Category = "Track" },
                        new() { Name = "Best Creative AI", Description = "Most compelling creative application", Value = "\u20ac3,000", Category = "Track" },
                        new() { Name = "Best Agent", Description = "Most impressive autonomous agent", Value = "\u20ac3,000", Category = "Track" },
                        new() { Name = "People's Choice", Description = "Voted by all participants", Value = "\u20ac1,500", Category = "Community" }
                    ],
                    Sponsors =
                    [
                        new() { Name = "Anthropic", Url = "https://anthropic.com", Tier = "Gold" },
                        new() { Name = "GitHub", Url = "https://github.com", Tier = "Gold" },
                        new() { Name = "Datadog", Url = "https://datadoghq.com", Tier = "Silver" },
                        new() { Name = "OpenAI", Url = "https://openai.com", Tier = "Silver" },
                        new() { Name = "Notion", Url = "https://notion.so", Tier = "Bronze" }
                    ],
                    Channels =
                    [
                        new() { Name = "Discord", Type = "Discord", Url = "https://discord.gg/ikon-ai" },
                        new() { Name = "Announcements", Type = "Slack", Url = "https://ikon-ai.slack.com" }
                    ],
                    Faq =
                    [
                        new() { Question = "Do I need a team before arriving?", Answer = "No — team formation happens Friday evening using our AI matching. Fill in your profile beforehand and you'll be paired with compatible teammates." },
                        new() { Question = "Can I use pre-existing code?", Answer = "You can use open-source libraries, pre-trained models, and boilerplate. Core application logic must be written during the hackathon. Past hackathon projects are not eligible." },
                        new() { Question = "What are the judging criteria?", Answer = "Innovation (25%), Technical execution (25%), Design and UX (20%), Impact (20%), Presentation (10%). All scores are initially generated by our AI judge and then refined by human judges." },
                        new() { Question = "Is there remote participation?", Answer = "Yes — Helsinki is the main venue but fully remote teams can participate via Discord. Remote teams pitch via video on Sunday." },
                        new() { Question = "Will food be provided?", Answer = "Dinners on Friday and Saturday, lunch on Sunday. Snacks and drinks 24/7. Vegan and gluten-free options available." }
                    ]
                }
            };

            await SaveHackathonAsync(hack);
            await SaveOrganiserAsync(ownerId, hack.Id);

            var criteria = new List<JudgingCriterion>
            {
                new() { HackathonId = hack.Id, Name = "Innovation", Description = "How novel and creative is the idea?", MaxScore = 10, Weight = 1.25, OrderIndex = 0 },
                new() { HackathonId = hack.Id, Name = "Technical execution", Description = "How well is the idea implemented?", MaxScore = 10, Weight = 1.25, OrderIndex = 1 },
                new() { HackathonId = hack.Id, Name = "Design & UX", Description = "How polished is the interface and experience?", MaxScore = 10, Weight = 1.0, OrderIndex = 2 },
                new() { HackathonId = hack.Id, Name = "Impact", Description = "How much value does this deliver to users?", MaxScore = 10, Weight = 1.0, OrderIndex = 3 },
                new() { HackathonId = hack.Id, Name = "Presentation", Description = "How clearly is the submission communicated?", MaxScore = 10, Weight = 0.5, OrderIndex = 4 }
            };

            foreach (var c in criteria)
            {
                await SaveCriterionAsync(c);
            }

            var badges = new List<Badge>
            {
                new() { Name = "First Match", Description = "Found your first AI-matched teammate", Icon = "heart-handshake", Color = "pink" },
                new() { Name = "Team Leader", Description = "Created a team", Icon = "crown", Color = "amber" },
                new() { Name = "Submitter", Description = "Shipped a submission", Icon = "rocket", Color = "indigo" },
                new() { Name = "Top 3", Description = "Finished in the top 3", Icon = "trophy", Color = "amber" },
                new() { Name = "Night Owl", Description = "Active past 2am", Icon = "moon", Color = "blue" }
            };

            foreach (var b in badges)
            {
                await SaveBadgeAsync(b);
            }

            Log.Instance.Info($"Seeded demo hackathon '{hack.Name}' with {criteria.Count} criteria and {badges.Count} badges");
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Seed demo hackathon failed: {ex.Message}");
        }
    }
}
