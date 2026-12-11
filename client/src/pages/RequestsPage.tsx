import { useEffect, useState } from "react";
import { accounts, api, daysOrHours, getErrorMessage, isExpired, kinds } from "../api.ts";
import type { WaitingResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

export function RequestsPage() {
  const { expire } = useAuth();
  // null = el jawab lissa ma wisil, ashan "Nothing is waiting." ma yiban ghalat
  const [waiting, setWaiting] = useState<WaitingResponse[] | null>(null);
  const [error, setError] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function load() {
    try {
      setWaiting(await api.requests.requestsGetWaiting());
    } catch (error) {
      showError(error);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function handleApprove(requestId: string) {
    setError("");

    try {
      await api.requests.requestsApprove({ requestId });
      await load();
    } catch (error) {
      showError(error);
    }
  }

  async function handleDecline(requestId: string) {
    setError("");

    try {
      await api.requests.requestsDecline({ requestId });
      await load();
    } catch (error) {
      showError(error);
    }
  }

  return (
    <>
      <div className="head">
        <h1>Requests</h1>
      </div>

      <div className="body">
        {error && <p className="error">{error}</p>}

        <div className="table">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>What</th>
                <th>Account</th>
                <th>Days or hours</th>
                <th>Warnings</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {waiting?.map(({ name, request, warnings }) => (
                <tr key={request.id}>
                  <td>{name}</td>
                  <td>{kinds[request.kind] ?? request.kind}</td>
                  <td>{accounts[request.account] ?? request.account}</td>
                  <td>{daysOrHours(request)}</td>
                  {/* el server byihsib el tahzirat, w el qarar lal muhasib */}
                  <td className="wrap">{warnings.join(", ")}</td>
                  <td>
                    <button onClick={() => handleApprove(request.id)}>Approve</button>{" "}
                    <button onClick={() => handleDecline(request.id)}>Decline</button>
                  </td>
                </tr>
              ))}
              {waiting?.length === 0 && (
                <tr>
                  <td className="empty" colSpan={6}>
                    Nothing is waiting.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </>
  );
}
