using Vivunity;
using System.Text;

public partial class VivunityApp
{
    private const LLMModel ViviModel = LLMModel.Claude46Sonnet;

    private void RenderViviPage(UIView view)
    {
        view.Column(["flex-1 min-h-screen bg-[--bg-background]"], content: view =>
        {
            view.Row([
                "items-center gap-3 px-6 py-4 border-b border-[--border-secondary] bg-[--bg-card]"
            ], content: view =>
            {
                view.Box([
                    "w-9 h-9 rounded-lg flex items-center justify-center",
                    "bg-gradient-to-br from-[--brand-500] to-[--brand-700]"
                ], content: v => v.Icon(["w-4 h-4 text-white"], name: "sparkles"));

                view.Column(["gap-0"], content: v =>
                {
                    v.Text(["text-base font-bold text-[--text-primary] font-heading"], "Vivi");
                    v.Text(["text-[11px] text-[--text-tertiary]"],
                        "Your Vivunity agent. Say \"create a hackathon called ...\" — no dashboard needed.");
                });
            });

            view.Column(["flex-1 overflow-auto px-6 py-6 gap-3"], content: view =>
            {
                if (_viviChat.Value.Count == 0)
                {
                    RenderViviEmptyState(view);
                }

                foreach (var msg in _viviChat.Value)
                {
                    RenderViviMessage(view, msg);
                }

                if (_viviThinking.Value)
                {
                    view.Row(["items-center gap-2 px-1"], content: v =>
                    {
                        v.Icon(["w-3.5 h-3.5 text-[--text-tertiary] motion-preset-pulse motion-duration-1500ms motion-loop"],
                            name: "circle-dashed");
                        v.Text(["text-xs text-[--text-tertiary] italic"], "Vivi is thinking...");
                    });
                }
            });

            view.Row([
                "px-6 py-4 border-t border-[--border-secondary] bg-[--bg-card] gap-2"
            ], content: view =>
            {
                view.TextField([
                    "flex-1 px-3 py-2 border border-[--border-primary] rounded-md text-sm bg-[--bg-background]"
                ],
                    value: _viviInput.Value,
                    placeholder: _viviThinking.Value ? "Vivi is working\u2026" : "Ask Vivi to do something\u2026",
                    onValueChange: async v => { _viviInput.Value = v; },
                    onSubmit: async submitted => await SubmitViviAsync(submitted ?? ""));

                view.Button([Button.PrimaryMd, "text-sm"], "Send",
                    disabled: _viviThinking.Value || string.IsNullOrWhiteSpace(_viviInput.Value),
                    onClick: async () => await SendViviMessageAsync());
            });
        });
    }

    private void RenderViviEmptyState(UIView view)
    {
        view.Column([
            "items-center justify-center gap-3 py-16 text-center"
        ], content: view =>
        {
            view.Icon(["w-10 h-10 text-[--text-quaternary]"], name: "sparkles");
            view.Text(["text-lg font-semibold text-[--text-primary] font-heading"], "Hi, I'm Vivi.");
            view.Text(["text-sm text-[--text-tertiary] max-w-md"],
                "I can create hackathons, change their status, list users and promote them, or just answer questions. Try: \"Create a hackathon called AI Summit next weekend in Helsinki\".");

            view.Row(["flex-wrap gap-2 justify-center mt-2 max-w-2xl"], content: view =>
            {
                ViviSuggestion(view, "Create a hackathon called Kallio AI Weekend for June 7-9 in Helsinki");
                ViviSuggestion(view, "List all hackathons");
                ViviSuggestion(view, "Publish the latest hackathon");
                ViviSuggestion(view, "Who are the users?");
            });
        });
    }

    private void ViviSuggestion(UIView view, string text)
    {
        var disabled = _viviThinking.Value;
        var style = disabled
            ? "px-3 py-1.5 text-xs rounded-full border border-[--border-tertiary] " +
              "bg-[--bg-card] text-[--text-secondary] opacity-50 pointer-events-none"
            : "px-3 py-1.5 text-xs rounded-full border border-[--border-tertiary] " +
              "bg-[--bg-card] text-[--text-secondary] cursor-pointer hover:bg-[--bg-secondary]";

        view.Box([style], onClick: async () => await SubmitViviAsync(text),
            content: v => v.Text(text: text));
    }

    private void RenderViviMessage(UIView view, ViviMessage msg)
    {
        var isUser = msg.Role == "user";

        view.Row([isUser ? "justify-end" : "justify-start"], content: view =>
        {
            view.Column(["max-w-[75%] gap-1"], content: view =>
            {
                if (msg.ToolCalls.Count > 0)
                {
                    foreach (var tc in msg.ToolCalls)
                    {
                        view.Row([
                            "items-center gap-1.5 px-2.5 py-1 rounded-md",
                            "bg-[--bg-secondary] border border-[--border-tertiary] text-[11px] text-[--text-tertiary]"
                        ], content: v =>
                        {
                            v.Icon(["w-3 h-3"], name: "wrench");
                            v.Text(["font-mono"], tc);
                        });
                    }
                }

                if (!string.IsNullOrWhiteSpace(msg.Content))
                {
                    var style = isUser
                        ? "bg-[--bg-brand-solid] text-white rounded-2xl rounded-br-sm px-4 py-2.5 text-sm whitespace-pre-wrap"
                        : "bg-[--bg-card] border border-[--border-secondary] text-[--text-primary] rounded-2xl rounded-bl-sm px-4 py-2.5 text-sm whitespace-pre-wrap";
                    view.Box([style], content: v => v.Text(text: msg.Content));
                }
            });
        });
    }

    private async Task SendViviMessageAsync()
    {
        await SubmitViviAsync(_viviInput.Value);
    }

    private async Task SubmitViviAsync(string text)
    {
        if (_viviThinking.Value) { return; }

        text = text.Trim();
        if (string.IsNullOrEmpty(text)) { return; }

        _viviInput.Value = "";
        _viviChat.Value = [.._viviChat.Value, new ViviMessage { Role = "user", Content = text }];
        _viviThinking.Value = true;

        try
        {
            await RunViviAgentAsync(text);
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"Vivi agent failed: {ex.Message}");
            AppendViviMessage("assistant", $"Sorry — I hit an error: {ex.Message}");
        }
        finally
        {
            _viviThinking.Value = false;
        }
    }

    private async Task RunViviAgentAsync(string userText)
    {
        var ctx = new KernelContext();

        foreach (var prior in _viviChat.Value.Take(_viviChat.Value.Count - 1))
        {
            var role = prior.Role == "user" ? MessageBlockRole.User : MessageBlockRole.Model;
            if (!string.IsNullOrWhiteSpace(prior.Content))
            {
                ctx = ctx.Add(new MessageBlock(role, prior.Content));
            }
        }

        var assistantMessage = new ViviMessage { Role = "assistant", Content = "" };
        var messageAdded = false;

        void AppendAssistantText(string chunk)
        {
            if (!messageAdded)
            {
                _viviChat.Value = [.._viviChat.Value, assistantMessage];
                messageAdded = true;
            }
            assistantMessage.Content += chunk;
            _viviChat.Value = [.._viviChat.Value];
        }

        void RecordToolCall(string summary)
        {
            if (!messageAdded)
            {
                _viviChat.Value = [.._viviChat.Value, assistantMessage];
                messageAdded = true;
            }
            assistantMessage.ToolCalls.Add(summary);
            _viviChat.Value = [.._viviChat.Value];
        }

        await foreach (var ev in Emerge.Run<string>(ViviModel, ctx, pass =>
        {
            pass.SystemPrompt = BuildViviSystemPrompt();
            pass.Command = userText;
            pass.Temperature = 0.3;
            pass.MaxOutputTokens = 4000;
            pass.MaxIterations = 8;
            pass.MaxToolCalls = 16;
            pass.UseJson = false;

            RegisterViviTools(pass);
        }))
        {
            switch (ev)
            {
                case ModelText<string> text:
                    AppendAssistantText(text.Text);
                    break;
                case ToolCallPlanned<string> planned:
                    RecordToolCall(planned.Call.Function.Name);
                    break;
            }
        }

        if (!messageAdded || string.IsNullOrWhiteSpace(assistantMessage.Content))
        {
            if (!messageAdded)
            {
                assistantMessage.Content = "Done.";
                _viviChat.Value = [.._viviChat.Value, assistantMessage];
            }
        }
    }

    private string BuildViviSystemPrompt()
    {
        var role = CurrentRole.ToString();
        var user = CurrentUser?.DisplayName ?? "an unknown user";
        var hacks = string.Join(", ", _hackathons.Value.Values
            .OrderByDescending(h => h.CreatedAt)
            .Take(5)
            .Select(h => $"{h.Name} [{h.Status}]"));

        return $$"""
            You are Vivi, the agent co-pilot for the Vivunity hackathon platform. You act on behalf of {{user}} (role: {{role}}).

            You use tools to get things done instead of just giving instructions. Prefer acting to describing.
            Keep replies short — one or two lines after using a tool is usually enough.

            Style:
            - Be concrete. If the user says "create a hackathon", call create_hackathon immediately with sensible defaults for anything not specified.
            - Default new hackathons to Status=Draft. Use status=Published only when asked to publish.
            - When users give fuzzy dates ("next weekend"), resolve to concrete ISO dates and mention them.
            - For destructive changes (publish, delete), confirm the intent first unless the user was explicit.

            Current context:
            - Recent hackathons: {{(string.IsNullOrEmpty(hacks) ? "(none yet)" : hacks)}}
            - Today is {{DateTimeOffset.UtcNow:yyyy-MM-dd}}.

            Only the Admin or Organiser role can create hackathons. The signed-in user has role {{role}}.
            """;
    }

    private void RegisterViviTools(EmergePass<string> pass)
    {
        pass.AddTool<string, string, string, string, string, string, int, int, Task<string>>(
            "create_hackathon",
            "Create a new hackathon. Dates must be ISO-8601 (e.g. 2026-06-07T09:00Z). Returns status + slug.",
            CreateHackathonToolAsync);

        pass.AddTool<string, string>(
            "list_hackathons",
            "List all hackathons with id, name, slug, status, and dates.",
            ListHackathonsTool);

        pass.AddTool<string, string, string, Task<string>>(
            "set_hackathon_status",
            "Change a hackathon's status by slug or name. Valid status values: Draft, Published, Active, Completed, Archived.",
            SetHackathonStatusToolAsync);

        pass.AddTool<string, string, string, string, Task<string>>(
            "update_hackathon_field",
            "Update a single hackathon field by slug or name. Supported fields: name, tagline, location, start_date, end_date.",
            UpdateHackathonFieldToolAsync);

        pass.AddTool<string, string>(
            "list_users",
            "List all users with their role and display name.",
            ListUsersTool);

        pass.AddTool<string, string, string, Task<string>>(
            "set_user_role",
            "Change a user's role by display name or email. Valid roles: Participant, Organiser, Judge, Admin. Admin-only.",
            SetUserRoleToolAsync);

        pass.AddTool<string, string, Task<string>>(
            "go_to_page",
            "Navigate the UI to a page. Valid pages: home, hackathons, dashboard, matches, messages, profile, admin, organiser, vivi.",
            NavigateToolAsync);
    }

    private async Task<string> CreateHackathonToolAsync(
        string name, string tagline, string startIso, string endIso,
        string location, int minTeam, int maxTeam)
    {
        if (_currentUserId.Value is not { } uid)
        {
            return "Error: no signed-in user";
        }

        if (!IsOrganiser)
        {
            return $"Error: user role is {CurrentRole}, only Organiser or Admin can create hackathons";
        }

        if (!DateTimeOffset.TryParse(startIso, out var start))
        {
            return $"Error: invalid start_iso '{startIso}' — use ISO 8601 like 2026-06-07T09:00Z";
        }
        if (!DateTimeOffset.TryParse(endIso, out var end))
        {
            return $"Error: invalid end_iso '{endIso}' — use ISO 8601 like 2026-06-09T18:00Z";
        }
        if (end <= start)
        {
            return "Error: end_date must be after start_date";
        }

        var slugBase = SlugifyName(name);
        var slug = slugBase;
        var suffix = 1;
        while (_hackathons.Value.Values.Any(h =>
            string.Equals(h.Slug, slug, StringComparison.OrdinalIgnoreCase)))
        {
            suffix++;
            slug = $"{slugBase}-{suffix}";
        }

        var hack = new Hackathon
        {
            Name = name,
            Slug = slug,
            TagLine = tagline ?? "",
            StartDate = start,
            EndDate = end,
            Location = string.IsNullOrWhiteSpace(location) ? "TBD" : location,
            Status = "Draft",
            MinTeamSize = minTeam <= 0 ? 2 : minTeam,
            MaxTeamSize = maxTeam <= 0 ? 6 : maxTeam
        };

        await SaveHackathonAsync(hack);
        await SaveOrganiserAsync(uid, hack.Id);

        _activeHackathonId.Value = hack.Id;
        SetStatus($"Vivi created {hack.Name}");

        return $"Created hackathon '{hack.Name}' (slug: {hack.Slug}, status: Draft, {start:yyyy-MM-dd} to {end:yyyy-MM-dd})";
    }

    private string ListHackathonsTool()
    {
        if (_hackathons.Value.Count == 0)
        {
            return "No hackathons yet.";
        }

        var sb = new StringBuilder();
        foreach (var h in _hackathons.Value.Values.OrderByDescending(h => h.CreatedAt))
        {
            sb.AppendLine($"- {h.Name} (slug: {h.Slug}, status: {h.Status}, {h.StartDate:yyyy-MM-dd}→{h.EndDate:yyyy-MM-dd}, location: {h.Location})");
        }
        return sb.ToString().TrimEnd();
    }

    private async Task<string> SetHackathonStatusToolAsync(string slugOrName, string status)
    {
        if (!IsOrganiser)
        {
            return $"Error: user role is {CurrentRole}, cannot change hackathon status";
        }

        var hack = FindHackathon(slugOrName);
        if (hack == null)
        {
            return $"Error: no hackathon found matching '{slugOrName}'";
        }

        hack.Status = status;
        await SaveHackathonAsync(hack);
        SetStatus($"Vivi set {hack.Name} status to {status}");
        return $"Set '{hack.Name}' status to {status}";
    }

    private async Task<string> UpdateHackathonFieldToolAsync(string slugOrName, string field, string value)
    {
        if (!IsOrganiser)
        {
            return $"Error: user role is {CurrentRole}, cannot update hackathon";
        }

        var hack = FindHackathon(slugOrName);
        if (hack == null)
        {
            return $"Error: no hackathon found matching '{slugOrName}'";
        }

        switch (field.ToLowerInvariant())
        {
            case "name":
                hack.Name = value;
                break;
            case "tagline":
                hack.TagLine = value;
                break;
            case "location":
                hack.Location = value;
                break;
            case "start_date":
            case "startdate":
                if (!DateTimeOffset.TryParse(value, out var sd)) { return $"Error: invalid date '{value}'"; }
                hack.StartDate = sd;
                break;
            case "end_date":
            case "enddate":
                if (!DateTimeOffset.TryParse(value, out var ed)) { return $"Error: invalid date '{value}'"; }
                hack.EndDate = ed;
                break;
            default:
                return $"Error: unsupported field '{field}'. Use: name, tagline, location, start_date, end_date.";
        }

        await SaveHackathonAsync(hack);
        return $"Updated '{hack.Name}' {field} to '{value}'";
    }

    private string ListUsersTool()
    {
        if (_users.Value.Count == 0)
        {
            return "No users yet.";
        }

        var sb = new StringBuilder();
        foreach (var u in _users.Value.Values.OrderBy(u => u.DisplayName))
        {
            sb.AppendLine($"- {u.DisplayName} ({u.Role})");
        }
        return sb.ToString().TrimEnd();
    }

    private async Task<string> SetUserRoleToolAsync(string nameOrEmail, string role)
    {
        if (!IsAdmin)
        {
            return $"Error: user role is {CurrentRole}, only Admin can change roles";
        }

        if (!Enum.TryParse<UserRole>(role, true, out var parsedRole))
        {
            return $"Error: invalid role '{role}'. Valid: Participant, Organiser, Judge, Admin.";
        }

        var target = _users.Value.Values.FirstOrDefault(u =>
            string.Equals(u.DisplayName, nameOrEmail, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Email, nameOrEmail, StringComparison.OrdinalIgnoreCase));

        if (target == null)
        {
            return $"Error: no user found matching '{nameOrEmail}'";
        }

        await Db.ExecuteAsync(app, DbName,
            "UPDATE users SET role = @role WHERE id = @id",
            ("@id", target.Id.ToString()), ("@role", parsedRole.ToString()));

        target.Role = parsedRole;
        _users.Value = new Dictionary<Guid, VivUser>(_users.Value);

        return $"Set {target.DisplayName} role to {parsedRole}";
    }

    private async Task<string> NavigateToolAsync(string page)
    {
        var target = page.Trim().ToLowerInvariant() switch
        {
            "home" or "landing" => VivPage.Landing,
            "hackathons" => VivPage.Hackathons,
            "dashboard" => VivPage.Dashboard,
            "matches" => VivPage.Matches,
            "messages" => VivPage.Messages,
            "profile" => VivPage.Profile,
            "admin" => VivPage.Admin,
            "organiser" or "organizer" or "manage" => VivPage.Organiser,
            "vivi" or "chat" or "agent" => VivPage.Vivi,
            _ => (VivPage?)null
        };

        if (target is not { } p)
        {
            return $"Error: unknown page '{page}'";
        }

        NavigateTo(p);
        await Task.Yield();
        return $"Navigated to {p}";
    }

    private Hackathon? FindHackathon(string slugOrName)
    {
        var needle = slugOrName.Trim();
        return _hackathons.Value.Values.FirstOrDefault(h =>
            string.Equals(h.Slug, needle, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(h.Name, needle, StringComparison.OrdinalIgnoreCase));
    }

    private void AppendViviMessage(string role, string content)
    {
        _viviChat.Value = [.._viviChat.Value, new ViviMessage { Role = role, Content = content }];
    }

    private static string SlugifyName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var c in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) { sb.Append(c); }
            else if (c == ' ' || c == '-' || c == '_') { sb.Append('-'); }
        }
        var slug = sb.ToString().Trim('-');
        while (slug.Contains("--")) { slug = slug.Replace("--", "-"); }
        if (string.IsNullOrEmpty(slug))
        {
            slug = "hackathon-" + Guid.NewGuid().ToString("N")[..6];
        }
        return slug;
    }
}
