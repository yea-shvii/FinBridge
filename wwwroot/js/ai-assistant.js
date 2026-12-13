(() => {
    const form = document.getElementById('ai-analysis-form');
    if (!form) return;
    const byId = id => document.getElementById(id);
    const button = byId('ai-analyze'), status = byId('ai-status'), results = byId('ai-results');
    const draft = byId('ai-draft'), use = byId('ai-use'), reply = byId('reply-body');
    let busy = false;
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (busy || !form.reportValidity()) return;
        busy = true;
        button.disabled = true;
        button.textContent = 'Analyzing…';
        results.hidden = true;
        draft.value = '';
        status.className = 'small mt-3 text-muted';
        status.textContent = 'Generating AI suggestions…';
        try {
            const response = await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin', headers: { Accept: 'application/json' } });
            if (response.redirected || !response.headers.get('content-type')?.includes('application/json')) {
                throw new Error('AI request could not be completed. Refresh the page and check your session.');
            }
            const data = await response.json();
            if (!response.ok) throw new Error(data.error || 'AI analysis unavailable.');
            byId('ai-summary').textContent = data.summary;
            const sentiment = byId('ai-sentiment');
            sentiment.textContent = data.sentiment;
            sentiment.className = 'badge mb-2 text-capitalize ' + ({positive:'bg-success',neutral:'bg-secondary',negative:'bg-danger'}[data.sentiment] || 'bg-secondary');
            byId('ai-reason').textContent = data.sentimentReason;
            byId('ai-actions').replaceChildren(...data.nextBestActions.map(action => {
                const li = document.createElement('li'); li.textContent = action.label; return li;
            }));
            draft.value = data.suggestedResponse;
            byId('ai-meta').textContent = `${data.model} · ${(data.latencyMs / 1000).toFixed(2)} s` + (data.historyTruncated ? ' · Selected conversation excerpts only' : '');
            status.textContent = 'Analysis ready. Review before using.';
            results.hidden = false;
        } catch (error) {
            status.className = 'small mt-3 text-danger';
            status.textContent = error instanceof Error ? error.message : 'AI analysis failed. You can still reply manually.';
        } finally {
            busy = false; button.disabled = false; button.textContent = 'Analyze ticket';
        }
    });
    use.addEventListener('click', () => {
        if (!reply || !draft.value.trim()) return;
        if (reply.value.trim() && !window.confirm('Replace the current reply draft with this suggestion?')) return;
        reply.value = draft.value;
        reply.focus();
        status.textContent = 'Draft copied to reply. Review it and click Send response yourself.';
    });
})();
