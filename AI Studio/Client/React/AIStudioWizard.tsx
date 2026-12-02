import React from "react";

type Topic = { Id: string; Title: string; Reason?: string; Audience?: string };
type PendingInteraction = {
  Id: string;
  Type: "SingleChoice" | "Approval" | string;
  Title: string;
  Message: string;
  Content?: string;
  Options?: Topic[];
};
type Session = { Id: string; Status: string; PendingInteraction?: PendingInteraction | null };
type Props = {
  session: Session;
  onRespond: (response: { requestId: string; value?: string; approved?: boolean }) => Promise<void>;
  busy?: boolean;
};

export default function AIStudioWizard({ session, onRespond, busy = false }: Props) {
  const pending = session.PendingInteraction;
  if (!pending) return <section aria-live="polite"><h2>{session.Status}</h2><p>No approval is currently required.</p></section>;
  return <section aria-live="polite" className="ai-studio-wizard">
    <header><small>AI Studio · Human review</small><h2>{pending.Title}</h2><p>{pending.Message}</p></header>
    {pending.Type === "SingleChoice" && <div>
      {(pending.Options || []).map(topic => <article key={topic.Id}>
        <h3>{topic.Title}</h3><p>{topic.Reason}</p>
        <button disabled={busy} onClick={() => onRespond({ requestId: pending.Id, value: topic.Id })}>Choose topic</button>
      </article>)}
    </div>}
    {pending.Type === "Approval" && <div>
      <pre style={{ whiteSpace: "pre-wrap", maxHeight: 420, overflow: "auto" }}>{pending.Content}</pre>
      <button disabled={busy} onClick={() => onRespond({ requestId: pending.Id, approved: true })}>Approve</button>
      <button disabled={busy} onClick={() => onRespond({ requestId: pending.Id, approved: false })}>Reject and pause</button>
    </div>}
  </section>;
}
