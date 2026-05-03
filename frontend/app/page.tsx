"use client";

import { useEffect, useState, type ReactNode } from "react";

type HeartbeatDto = {
  connected: boolean;
  heartbeatRaw: number | null;
  heartbeatIsAlive: boolean;
  lastReadUtc: string | null;
  error: string | null;
};

const apiBase =
  process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5192";

const plcIp = process.env.NEXT_PUBLIC_PLC_IP ?? "192.168.0.71";
const plcRack = process.env.NEXT_PUBLIC_PLC_RACK ?? "0";
const plcSlot = process.env.NEXT_PUBLIC_PLC_SLOT ?? "1";
const dbNumber = process.env.NEXT_PUBLIC_PLC_DB_NUMBER ?? "1";
const dbWordOffset = process.env.NEXT_PUBLIC_PLC_DB_WORD_OFFSET ?? "6";

function Row({
  label,
  children,
}: {
  label: string;
  children: ReactNode;
}) {
  return (
    <div className="space-y-1">
      <div className="text-sm text-zinc-500">{label}</div>
      <div className="text-xl font-semibold tracking-tight">{children}</div>
    </div>
  );
}

export default function Home() {
  const [data, setData] = useState<HeartbeatDto | null>(null);
  const [fetchError, setFetchError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function tick() {
      try {
        const res = await fetch(`${apiBase}/api/heartbeat`, {
          cache: "no-store",
        });
        if (!res.ok) {
          throw new Error(`HTTP ${res.status}`);
        }
        const json = (await res.json()) as HeartbeatDto;
        if (!cancelled) {
          setData(json);
          setFetchError(null);
        }
      } catch (e) {
        if (!cancelled) {
          setFetchError(e instanceof Error ? e.message : "Request failed");
        }
      }
    }

    void tick();
    const id = setInterval(() => void tick(), 1000);
    return () => {
      cancelled = true;
      clearInterval(id);
    };
  }, []);

  const connected = data?.connected ?? false;
  const alive = data?.heartbeatIsAlive ?? false;

  return (
    <div className="min-h-full bg-zinc-100 px-6 py-10 text-zinc-900">
      <div className="mx-auto max-w-lg">
        <h1 className="mb-6 text-2xl font-semibold tracking-tight">
          PLC heartbeat (Siemens S7)
        </h1>

        <div className="rounded-xl border border-zinc-200 bg-white p-6 shadow-sm space-y-5">
          <Row label="PLC">
            {plcIp} (rack {plcRack}, slot {plcSlot})
          </Row>
          <Row label="Tag">
            DB{dbNumber}.DBW{dbWordOffset}
          </Row>

          <Row label="Connection">
            <span className={fetchError ? "text-red-600" : connected ? "text-emerald-600" : "text-red-600"}>
              {fetchError ?? (connected ? "Connected" : "Disconnected")}
            </span>
          </Row>

          <Row label="Heartbeat raw value">
            {data?.heartbeatRaw ?? "—"}
          </Row>

          <Row label="Alive (non-zero)">
            <span className={alive ? "text-emerald-600" : "text-red-600"}>
              {data ? (alive ? "TRUE" : "FALSE") : "—"}
            </span>
          </Row>

          <Row label="Last read (UTC)">{data?.lastReadUtc ?? "—"}</Row>

          <Row label="Error">
            <span className={data?.error ? "text-red-600" : undefined}>
              {data?.error ?? "—"}
            </span>
          </Row>
        </div>

        <p className="mt-6 text-sm text-zinc-500">
          API:{" "}
          <code className="rounded bg-zinc-200 px-1.5 py-0.5 text-zinc-800">
            {apiBase}/api/heartbeat
          </code>
        </p>
      </div>
    </div>
  );
}
