public partial class VivunityApp
{
    private readonly ClientReactive<string> _messageInput = new("");

    private void RenderMessagesPage(UIView view)
    {
        view.Row(["flex-1 min-h-screen"], content: view =>
        {
            view.Column(["w-72 border-r border-[--border-secondary] bg-[--bg-card] shrink-0"], content: view =>
            {
                view.Text(["px-4 py-3 text-sm font-semibold border-b border-[--border-secondary]"], "Conversations");
                view.Column(["flex-1 overflow-auto"], content: view =>
                {
                    var partners = _matches.Value
                        .Where(m => m.Saved)
                        .Select(m => m.MatchedUserId)
                        .Distinct()
                        .ToList();

                    if (partners.Count == 0)
                    {
                        view.Text(["text-xs text-[--text-tertiary] italic px-4 py-3"], "Save matches to start conversations");
                    }

                    foreach (var pid in partners)
                    {
                        if (!_users.Value.TryGetValue(pid, out var u)) { continue; }
                        var active = _messagingPartnerId.Value == pid;
                        var style = active
                            ? "px-4 py-3 border-b border-[--border-tertiary] bg-[--bg-brand-primary] cursor-pointer"
                            : "px-4 py-3 border-b border-[--border-tertiary] cursor-pointer hover:bg-[--bg-secondary]";

                        view.Box([style],
                            onClick: async () =>
                            {
                                _messagingPartnerId.Value = pid;
                                await LoadConversationAsync(pid);
                            },
                            content: v => v.Text(["text-sm font-medium"], u.DisplayName));
                    }
                });
            });

            view.Column(["flex-1 bg-[--bg-secondary]"], content: view =>
            {
                if (_messagingPartnerId.Value is not { } partnerId ||
                    !_users.Value.TryGetValue(partnerId, out var partner))
                {
                    view.Box(["flex-1 flex items-center justify-center"], content: v =>
                        v.Text(["text-sm text-[--text-tertiary]"], "Select a conversation"));
                    return;
                }

                view.Text(["px-4 py-3 bg-[--bg-card] border-b border-[--border-secondary] text-sm font-semibold"], partner.DisplayName);

                view.Column(["flex-1 overflow-auto px-4 py-4 gap-2"], content: view =>
                {
                    foreach (var msg in _activeMessages.Value.OrderBy(m => m.CreatedAt))
                    {
                        var isMe = msg.SenderId == _currentUserId.Value;
                        view.Row([isMe ? "justify-end" : "justify-start"], content: v =>
                        {
                            var style = isMe
                                ? "bg-[--bg-brand-solid] text-white rounded-2xl rounded-br-sm px-3 py-2 max-w-[70%]"
                                : "bg-[--bg-card] border border-[--border-secondary] rounded-2xl rounded-bl-sm px-3 py-2 max-w-[70%]";
                            v.Box([style], content: b =>
                                b.Text(["text-sm whitespace-pre-wrap"], msg.Content));
                        });
                    }
                });

                view.Row(["px-4 py-3 border-t border-[--border-secondary] bg-[--bg-card] gap-2"], content: view =>
                {
                    view.TextField(["flex-1 px-3 py-2 border border-[--border-primary] rounded-md text-sm"],
                        value: _messageInput.Value,
                        placeholder: "Type a message\u2026",
                        onValueChange: async v => { _messageInput.Value = v; },
                        onSubmit: async submitted => await SendCurrentMessageAsync(submitted));
                    view.Button([Button.PrimaryMd, "text-sm"], "Send",
                        disabled: string.IsNullOrWhiteSpace(_messageInput.Value),
                        onClick: async () => await SendCurrentMessageAsync());
                });
            });
        });
    }

    private async Task SendCurrentMessageAsync()
    {
        await SendCurrentMessageAsync(_messageInput.Value);
    }

    private async Task SendCurrentMessageAsync(string? submitted)
    {
        if (_currentUserId.Value is not { } me) { return; }
        if (_messagingPartnerId.Value is not { } partner) { return; }
        var text = (submitted ?? "").Trim();
        if (string.IsNullOrEmpty(text)) { return; }

        _messageInput.Value = "";
        await SaveMessageAsync(new DirectMessage
        {
            SenderId = me,
            RecipientId = partner,
            Content = text
        });
    }
}
