import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

const TRUSTED_ASSOCIATIONS = new Set(['OWNER', 'MEMBER', 'COLLABORATOR']);

const NOTICE_MARKER = '<!-- stager-guard-notice -->';

/**
 * Strip mid-identifier PowerShell backticks and CMD carets so obfuscated cmdlets
 * like ``i`ex`` or ``p^o^w^e^r^s^h^e^l^l`` normalize to plain tokens.
 */
function stripMidWordEscapes(text) {
  return text.replace(/([a-zA-Z0-9_-])[`^]+(?=[a-zA-Z0-9_-])/g, '$1');
}

/**
 * Collapse simple quoted string concatenations like `'htt'+'ps://'` or `"i"+"ex"`.
 */
function collapseStringConcat(text) {
  let prev;
  let current = text;
  do {
    prev = current;
    current = current.replace(/(['"])\s*\+\s*['"]/g, '');
  } while (current !== prev);
  return current;
}

const EVASION_TOKENS = [
  'powershell',
  'pwsh',
  'invoke-expression',
  'invoke-restmethod',
  'invoke-webrequest',
  'downloadstring',
  'downloadfile',
  'frombase64string',
  'iex',
  'irm',
  'iwr',
  'mshta',
];

/**
 * Inspect untrusted issue/comment text for command-delivery stagers and
 * PowerShell/shell obfuscation. Returns matched rule IDs (empty if clean).
 */
export function detectMaliciousStager(text) {
  if (typeof text !== 'string' || text.length === 0) return [];

  const deobf = stripMidWordEscapes(text);
  const joined = collapseStringConcat(deobf);
  const matched = [];

  // 1. Mid-identifier backtick/caret evasion around stager keywords.
  const tokenRe = new RegExp(`\\b(?:${EVASION_TOKENS.join('|')})\\b`, 'gi');
  const rawTokens = new Set((text.match(tokenRe) || []).map((t) => t.toLowerCase()));
  const deobfTokens = new Set((deobf.match(tokenRe) || []).map((t) => t.toLowerCase()));
  for (const tok of deobfTokens) {
    if (!rawTokens.has(tok)) {
      matched.push('obfuscated_cmdlet_evasion');
      break;
    }
  }

  // 2. PowerShell remote fetch paired with execution.
  const psFetch =
    /\b(?:irm|iwr|invoke-restmethod|invoke-webrequest|downloadstring|downloadfile|openread|start-bitstransfer|webclient|httpclient|bitsadmin)\b/i;
  const psExec =
    /\b(?:iex|invoke-expression|start-process|saps)\b|\[scriptblock\]::create\b|\|\s*(?:pwsh|powershell|iex)\b|(?:^|[;\r\n|])\s*[&.]\s*\(/im;
  if (psFetch.test(joined) && psExec.test(joined)) {
    matched.push('ps_download_exec');
  }

  // 3. Obfuscated string-formatting / char-code / base64 decoding with PowerShell context.
  const psObfuscation =
    /(?:\{\d+\}[^{}\r\n]{0,80}-f\s*['"]|\s-f\s*['"][^'"\r\n]+['"]\s*,|\[char(?:\[\])?\]\s*\d+|\bfrombase64string\b|\[convert\]::frombase64)/i;
  const psContext =
    /\b(?:iex|irm|iwr|invoke-expression|invoke-restmethod|invoke-webrequest|powershell|pwsh|webclient|downloadstring|start-process)\b|\[scriptblock\]::create\b/i;
  if (psObfuscation.test(joined) && psContext.test(joined)) {
    matched.push('ps_obfuscated_format_exec');
  }

  // 4. Encoded or hidden-window PowerShell invocation.
  const psEncodedOrHidden =
    /\b(?:powershell|pwsh)(?:\.exe)?\b[^\r\n]{0,200}(?:-(?:enc|encodedcommand|e)\s+[A-Za-z0-9+/=]{16,}|-(?:w|windowstyle)\s+hidden\b)/i;
  if (psEncodedOrHidden.test(joined)) {
    matched.push('ps_encoded_or_hidden');
  }

  // 5. Direct Invoke-Expression / piped or invoked iex / wildcard Get-Command call.
  const directIex =
    /\binvoke-expression\b|\|\s*iex\b|\biex\s*(?:\(|\$)|&\s*\(\s*(?:gcm|get-command|dir\s+alias:)\b|\[scriptblock\]::create\s*\(/i;
  if (directIex.test(joined)) {
    matched.push('ps_iex_or_dynamic_exec');
  }

  // 6. Shell download-and-execute (curl/wget/base64 piped to sh/bash/interpreters).
  const shellPipeExec =
    /(?:^|[^\w-])(?:curl|wget)\b[^\r\n|;]{1,300}\|\s*(?:sudo\s+)?(?:ba|z|da)?sh\b|(?:^|[^\w-])(?:curl|wget)\b[^\r\n|;]{1,300}\|\s*(?:python[23]?|perl|ruby|node|osascript)\b|\b(?:ba|z)?sh\s+<\(\s*(?:curl|wget)\b|\bbase64\s+(?:-d|-D|--decode)\b[^\r\n|;]{0,120}\|\s*(?:sudo\s+)?(?:ba|z|da)?sh\b/i;
  if (shellPipeExec.test(joined)) {
    matched.push('shell_pipe_exec');
  }

  // 7. Windows LOLBin remote stagers.
  const lolbinStager =
    /\bmshta(?:\.exe)?\s+(?:https?:|javascript:|vbscript:)|\bcertutil(?:\.exe)?\b[^\r\n]{0,120}-urlcache\b|\brundll32(?:\.exe)?\b[^\r\n]{0,120}(?:javascript:|mshtml|url\.dll)|\bcmd(?:\.exe)?\s+\/c\b[^\r\n]{0,200}(?:curl|bitsadmin|certutil|mshta|powershell)[^\r\n]{0,200}https?:/i;
  if (lolbinStager.test(joined)) {
    matched.push('lolbin_stager');
  }

  return matched;
}

async function ghRequest(token, path, { method = 'GET', body } = {}) {
  const res = await fetch(`https://api.github.com${path}`, {
    method,
    headers: {
      Accept: 'application/vnd.github+json',
      Authorization: `Bearer ${token}`,
      'X-GitHub-Api-Version': '2022-11-28',
      ...(body !== undefined ? { 'Content-Type': 'application/json' } : {}),
    },
    ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
  });

  if (!res.ok) {
    const errText = await res.text();
    throw new Error(`GitHub API ${method} ${path} failed (${res.status}): ${errText}`);
  }
  if (res.status === 204) return null;
  const text = await res.text();
  return text ? JSON.parse(text) : null;
}

function buildWarningComment(login, rules) {
  return [
    NOTICE_MARKER,
    `Removed content from \`@${login}\` because it matched an automated command-execution / obfuscation check (\`${rules.join('`, `')}\`).`,
    '',
    '**Do not run commands from deleted comments** (including if you received a copy by email). UCU maintainers will never ask you to paste `irm`/`iex`, `curl | sh`, or obfuscated PowerShell commands to fix a crash.',
    '',
    '_This is an automatic check. Maintainers can review the matched rule IDs in the Actions run log._',
  ].join('\n');
}

async function hasRecentNoticeForUser(api, repo, issueNumber, login) {
  const since = new Date(Date.now() - 15 * 60 * 1000).toISOString();
  const comments = await api(
    `/repos/${repo}/issues/${issueNumber}/comments?per_page=100&since=${encodeURIComponent(since)}`
  );
  if (!Array.isArray(comments) || comments.length === 0) return false;
  return comments.some(
    (c) =>
      typeof c?.body === 'string' &&
      c.body.includes(NOTICE_MARKER) &&
      c.body.includes(`\`@${login}\``)
  );
}

export async function handleEvent({ eventName, event, repo, token, apiClient }) {
  const api = apiClient || ((path, opts) => ghRequest(token, path, opts));

  if (eventName === 'issues') {
    const issue = event.issue;
    if (!issue || TRUSTED_ASSOCIATIONS.has(issue.author_association)) {
      return { action: 'skipped', reason: 'trusted_or_missing' };
    }
    const rules = detectMaliciousStager(`${issue.title || ''}\n${issue.body || ''}`);
    if (rules.length === 0) {
      return { action: 'clean' };
    }

    await api(`/repos/${repo}/issues/${issue.number}`, {
      method: 'PATCH',
      body: {
        body: '[Removed automatically: matched a malicious command/script pattern.]',
        state: 'closed',
        state_reason: 'not_planned',
      },
    });
    await api(`/repos/${repo}/issues/${issue.number}/comments`, {
      method: 'POST',
      body: { body: buildWarningComment(issue.user.login, rules) },
    });
    await api(`/repos/${repo}/issues/${issue.number}/lock`, {
      method: 'PUT',
      body: { lock_reason: 'spam' },
    });

    return { action: 'moderated_issue', issue: issue.number, author: issue.user.login, rules };
  }

  if (eventName === 'issue_comment' || eventName === 'pull_request_review_comment') {
    const comment = event.comment;
    if (!comment || TRUSTED_ASSOCIATIONS.has(comment.author_association)) {
      return { action: 'skipped', reason: 'trusted_or_missing' };
    }
    if (comment.user?.login === 'github-actions[bot]') {
      return { action: 'skipped', reason: 'self' };
    }

    const rules = detectMaliciousStager(comment.body || '');
    if (rules.length === 0) {
      return { action: 'clean' };
    }

    const deletePath =
      eventName === 'issue_comment'
        ? `/repos/${repo}/issues/comments/${comment.id}`
        : `/repos/${repo}/pulls/comments/${comment.id}`;

    await api(deletePath, { method: 'DELETE' });

    const issueNumber = event.issue?.number || event.pull_request?.number;
    if (issueNumber) {
      const alreadyNoticed = await hasRecentNoticeForUser(api, repo, issueNumber, comment.user.login);
      if (!alreadyNoticed) {
        await api(`/repos/${repo}/issues/${issueNumber}/comments`, {
          method: 'POST',
          body: { body: buildWarningComment(comment.user.login, rules) },
        });
      }
    }

    return { action: 'deleted_comment', commentId: comment.id, issue: issueNumber, author: comment.user.login, rules };
  }

  return { action: 'skipped', reason: 'unsupported_event' };
}

async function main() {
  const token = process.env.GH_TOKEN;
  const repo = process.env.GITHUB_REPOSITORY;
  const eventName = process.env.GITHUB_EVENT_NAME;
  const eventPath = process.env.GITHUB_EVENT_PATH;

  if (!token || !repo || !eventName || !eventPath) {
    throw new Error('Missing required GitHub Actions environment variables.');
  }

  const event = JSON.parse(readFileSync(eventPath, 'utf8'));
  const result = await handleEvent({ eventName, event, repo, token });

  // Log metadata only — never echo attacker payloads or URLs to public Actions logs.
  console.log(JSON.stringify(result));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main().catch((err) => {
    console.error(err.message || err);
    process.exit(1);
  });
}
