using System.Text;
using System.Text.Json;
using Ikon.AI.Emergence;
using Ikon.AI.Kernel;
using Ikon.AI.LLM;

public partial class VivunityApp
{
    private const LLMModel Model = LLMModel.Claude46Sonnet;

    private async Task<MatchResult> AnalyzeMatchAsync(Profile a, Profile b)
    {
        var userA = _users.Value.GetValueOrDefault(a.UserId);
        var userB = _users.Value.GetValueOrDefault(b.UserId);

        var prompt = $$"""
            Analyze the compatibility of two hackathon participants for forming a team together.

            PERSON A — {{userA?.DisplayName ?? "Person A"}}:
            {{(string.IsNullOrWhiteSpace(a.ProfileText) ? "(no profile text)" : a.ProfileText)}}
            Structured: skills={{string.Join(", ", a.Skills)}}, interests={{string.Join(", ", a.Interests)}}, experience={{a.Experience}}, looking for team={{a.LookingForTeam}}

            PERSON B — {{userB?.DisplayName ?? "Person B"}}:
            {{(string.IsNullOrWhiteSpace(b.ProfileText) ? "(no profile text)" : b.ProfileText)}}
            Structured: skills={{string.Join(", ", b.Skills)}}, interests={{string.Join(", ", b.Interests)}}, experience={{b.Experience}}, looking for team={{b.LookingForTeam}}

            Return JSON with:
            - Score: 0-100, overall compatibility
            - Rationale: 2-3 sentences explaining why they'd work well together (or not)
            - RedFlags: list of specific concerns (empty if none)
            - SuggestedRoles: list of role suggestions, one per person
            """;

        var (result, _) = await Emerge.Run<MatchResult>(Model, new KernelContext(), pass =>
        {
            pass.SystemPrompt = "You are an expert at evaluating team compatibility for hackathon teams. Be direct and specific.";
            pass.Command = prompt + "\n\nReturn JSON:\n" + pass.JsonSchema;
            pass.Temperature = 0.3;
            pass.MaxOutputTokens = 2000;
        }).FinalAsync();

        return result;
    }

    private async Task ComputeAllMatchesAsync(Guid userId)
    {
        if (!_profiles.Value.TryGetValue(userId, out var me))
        {
            return;
        }

        _isBusy.Value = true;
        SetStatus("Analyzing matches with AI...");

        try
        {
            var candidates = _profiles.Value.Values
                .Where(p => p.UserId != userId && !string.IsNullOrWhiteSpace(p.ProfileText))
                .ToList();

            foreach (var candidate in candidates)
            {
                try
                {
                    var result = await AnalyzeMatchAsync(me, candidate);
                    await SaveMatchAsync(new UserMatch
                    {
                        UserId = userId,
                        MatchedUserId = candidate.UserId,
                        Score = result.Score,
                        Rationale = result.Rationale,
                        RedFlags = result.RedFlags,
                        SuggestedRoles = result.SuggestedRoles
                    });
                }
                catch (Exception ex)
                {
                    Log.Instance.Warning($"Match analysis failed for {candidate.UserId}: {ex.Message}");
                }
            }

            await LoadMatchesForUserAsync(userId);
            SetStatus($"Analyzed {candidates.Count} potential matches");
        }
        finally
        {
            _isBusy.Value = false;
        }
    }

    private async Task<ProfileReview> ReviewProfileAsync(Profile profile)
    {
        var prompt = $$"""
            Review this user profile for a hackathon matching platform and suggest improvements.

            Profile text:
            {{profile.ProfileText}}

            Skills: {{string.Join(", ", profile.Skills)}}
            Experience: {{profile.Experience}}

            Give concise, actionable feedback. What's missing? What would help the AI match them better?
            """;

        var (result, _) = await Emerge.Run<ProfileReview>(Model, new KernelContext(), pass =>
        {
            pass.SystemPrompt = "You review hackathon participant profiles and suggest concrete improvements.";
            pass.Command = prompt + "\n\nReturn JSON:\n" + pass.JsonSchema;
            pass.Temperature = 0.4;
            pass.MaxOutputTokens = 1500;
        }).FinalAsync();

        return result;
    }

    private async Task<OrganiserResponse> ProcessOrganiserMessageAsync(
        Hackathon hack,
        string userMessage,
        IReadOnlyList<OrganiserChatMessage> history)
    {
        var historyText = new StringBuilder();
        foreach (var m in history.TakeLast(10))
        {
            historyText.AppendLine($"{m.Role}: {m.Content}");
        }

        var contentJson = JsonSerializer.Serialize(hack.Content, _jsonOpts);

        var prompt = $$"""
            You are the organiser AI assistant for a hackathon called "{{hack.Name}}".

            Current hackathon details:
            - Name: {{hack.Name}}
            - Slug: {{hack.Slug}}
            - Dates: {{hack.StartDate:yyyy-MM-dd HH:mm}} to {{hack.EndDate:yyyy-MM-dd HH:mm}}
            - Location: {{hack.Location}}
            - Team size: {{hack.MinTeamSize}}-{{hack.MaxTeamSize}}
            - Status: {{hack.Status}}

            Current content (JSON):
            {{contentJson}}

            Recent chat history:
            {{historyText}}

            User's new request:
            {{userMessage}}

            Respond helpfully. If the user is asking you to modify the hackathon, return the full updated HackathonContent
            in UpdatedContent. If they're asking to modify core hackathon settings (name, dates, team size, location, tagline),
            return the full updated Hackathon in UpdatedHackathon. Always return AssistantMessage explaining what you did.
            If the user is just asking a question, only return AssistantMessage.

            When creating content, be thorough:
            - Schedules should have realistic times covering the whole hackathon duration
            - Tracks should be themed (e.g. "Sustainability", "AI/ML", "Developer Tools")
            - Challenges go inside tracks
            - Prizes can be per-challenge or overall
            - FAQ should cover common questions
            """;

        var (result, _) = await Emerge.Run<OrganiserResponse>(Model, new KernelContext(), pass =>
        {
            pass.SystemPrompt = "You are a helpful organiser co-pilot for hackathons. You can create and modify hackathon content through conversation.";
            pass.Command = prompt + "\n\nReturn JSON:\n" + pass.JsonSchema;
            pass.Temperature = 0.5;
            pass.MaxOutputTokens = 8000;
        }).FinalAsync();

        return result;
    }

    private async Task SendOrganiserMessageAsync(Guid hackathonId, string userMessage)
    {
        if (!_hackathons.Value.TryGetValue(hackathonId, out var hack)) { return; }

        _isBusy.Value = true;

        try
        {
            await SaveOrganiserChatAsync(new OrganiserChatMessage
            {
                HackathonId = hackathonId,
                Role = "user",
                Content = userMessage
            });

            var response = await ProcessOrganiserMessageAsync(hack, userMessage, _organiserChats.Value);

            if (response.UpdatedHackathon != null)
            {
                var updated = response.UpdatedHackathon;
                updated.Id = hack.Id;
                if (response.UpdatedContent != null)
                {
                    updated.Content = response.UpdatedContent;
                }
                else
                {
                    updated.Content = hack.Content;
                }
                await SaveHackathonAsync(updated);
            }
            else if (response.UpdatedContent != null)
            {
                hack.Content = response.UpdatedContent;
                await SaveHackathonAsync(hack);
            }

            await SaveOrganiserChatAsync(new OrganiserChatMessage
            {
                HackathonId = hackathonId,
                Role = "assistant",
                Content = response.AssistantMessage
            });
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Organiser AI failed: {ex.Message}");
            SetStatus($"AI error: {ex.Message}");
        }
        finally
        {
            _isBusy.Value = false;
        }
    }

    private async Task<TeamAssistantReply> TeamAssistantReplyAsync(
        Team team,
        IReadOnlyList<TeamMember> members,
        IReadOnlyList<TeamChatMessage> history,
        string userMessage)
    {
        var memberText = new StringBuilder();
        foreach (var m in members)
        {
            if (_users.Value.TryGetValue(m.UserId, out var u))
            {
                memberText.AppendLine($"- {u.DisplayName}{(m.IsLeader ? " (leader)" : "")} — {m.Role}");
            }
        }

        var historyText = new StringBuilder();
        foreach (var m in history.TakeLast(15))
        {
            var sender = m.UserId == null ? "AI" : (_users.Value.TryGetValue(m.UserId.Value, out var su) ? su.DisplayName : "User");
            historyText.AppendLine($"{sender}: {m.Content}");
        }

        var prompt = $$"""
            You are the AI assistant in a hackathon team room for team "{{team.Name}}".

            Team info:
            - Status: {{team.Status}}
            - Target size: {{team.TargetSize}}
            - Description: {{team.Description}}

            Members:
            {{memberText}}

            Recent conversation:
            {{historyText}}

            Latest user message:
            {{userMessage}}

            Help the team with: task breakdown, submission drafting, deadline reminders, scope decisions.
            Be concise and actionable. Don't repeat what's already been said.
            """;

        var (result, _) = await Emerge.Run<TeamAssistantReply>(Model, new KernelContext(), pass =>
        {
            pass.SystemPrompt = "You are a helpful hackathon team assistant.";
            pass.Command = prompt + "\n\nReturn JSON:\n" + pass.JsonSchema;
            pass.Temperature = 0.6;
            pass.MaxOutputTokens = 2000;
        }).FinalAsync();

        return result;
    }

    private async Task SendTeamChatAsync(Guid teamId, string userMessage)
    {
        if (_currentUserId.Value is not { } uid) { return; }
        if (!_teams.Value.TryGetValue(teamId, out var team)) { return; }

        await SaveTeamChatAsync(new TeamChatMessage
        {
            TeamId = teamId,
            UserId = uid,
            Content = userMessage
        });

        _isBusy.Value = true;

        try
        {
            var members = _teamMembers.Value.Where(m => m.TeamId == teamId).ToList();
            var reply = await TeamAssistantReplyAsync(team, members, _teamChats.Value, userMessage);

            await SaveTeamChatAsync(new TeamChatMessage
            {
                TeamId = teamId,
                UserId = null,
                Content = reply.Message
            });
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Team AI failed: {ex.Message}");
        }
        finally
        {
            _isBusy.Value = false;
        }
    }

    private async Task<PreScoreResult> PreScoreSubmissionAsync(Submission sub, IReadOnlyList<JudgingCriterion> criteria)
    {
        var criteriaText = new StringBuilder();
        foreach (var c in criteria)
        {
            criteriaText.AppendLine($"- [{c.Id}] {c.Name} (max {c.MaxScore}, weight {c.Weight}): {c.Description}");
        }

        var prompt = $$"""
            Pre-score this hackathon submission against the judging criteria. Your scores are suggestions for judges
            to review and adjust.

            Submission title: {{sub.Title}}
            Description:
            {{sub.DescriptionMd}}

            Links: {{string.Join(", ", sub.Links)}}

            Criteria:
            {{criteriaText}}

            For each criterion, return a score (0 to max), a one-sentence rationale, and the criterion ID.
            Also provide an OverallSummary: a 2-sentence assessment of the project.
            """;

        var (result, _) = await Emerge.Run<PreScoreResult>(Model, new KernelContext(), pass =>
        {
            pass.SystemPrompt = "You are an experienced hackathon judge. Score fairly and explain your reasoning.";
            pass.Command = prompt + "\n\nReturn JSON:\n" + pass.JsonSchema;
            pass.Temperature = 0.2;
            pass.MaxOutputTokens = 3000;
        }).FinalAsync();

        return result;
    }

    private async Task CreateHackathonAsync()
    {
        if (_currentUserId.Value is not { } uid) { return; }

        var hack = new Hackathon
        {
            Name = "New Hackathon",
            Slug = "hackathon-" + Guid.NewGuid().ToString("N")[..8],
            TagLine = "",
            StartDate = DateTimeOffset.UtcNow.AddDays(7),
            EndDate = DateTimeOffset.UtcNow.AddDays(9),
            Location = "TBD",
            Status = "Draft"
        };

        await SaveHackathonAsync(hack);
        await SaveOrganiserAsync(uid, hack.Id);

        _activeHackathonId.Value = hack.Id;
        SetStatus($"Created {hack.Name} — describe it in the chat to get started");
    }
}
