import { Fragment, useEffect, useState } from "react";
import { accounts, api, day, getErrorMessage, isExpired } from "../api.ts";
import type { EmployeeBalancesResponse, WaitingResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

export function RequestsPage() {
  const { expire } = useAuth();
  const [waiting, setWaiting] = useState<WaitingResponse[]>([]);
  const [balances, setBalances] = useState<EmployeeBalancesResponse[]>([]);
  const [error, setError] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  // el tnen sawa, ashan el rafd wel ilgha byirajjeu saat lal saldo
  async function load() {
    try {
      setWaiting(await api.requests.requestsGetWaiting());
      setBalances(await api.balances.balancesGetAll());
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

  // el amud bas iza fi mowazzaf elo akhir yom
  const leaving = balances.some(employee => employee.lastDay != null);

  return (
    <main>
      <h1>Requests</h1>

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
          {waiting.map(({ name, request, warnings }) => (
            <tr key={request.id}>
              <td>{name}</td>
              <td>{request.kind}</td>
              <td>{accounts[request.account] ?? request.account}</td>
              <td>
                {request.kind === "transfer"
                  ? `${request.hours?.toFixed(2)} h`
                  : `${day(request.firstDay)} to ${day(request.lastDay)}`}
              </td>
              {/* el server byihsib el tahzirat, w el qarar lal muhasib */}
              <td>{warnings.join(", ")}</td>
              <td>
                <button onClick={() => handleApprove(request.id)}>Approve</button>{" "}
                <button onClick={() => handleDecline(request.id)}>Decline</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {error && <p className="error">{error}</p>}

      <h2>Balances</h2>
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Account</th>
            <th>Today</th>
            {leaving && <th>Left on the last day</th>}
            <th>Left when it expires</th>
          </tr>
        </thead>
        <tbody>
          {/* saff la kol hsab, fa kol mowazzaf elo saffen */}
          {balances.map(employee => (
            <Fragment key={employee.userId}>
              {employee.accounts.map(balance => (
                <tr key={balance.account}>
                  <td>{employee.name}</td>
                  <td>{accounts[balance.account] ?? balance.account}</td>
                  <td>{balance.today.toFixed(2)} h</td>
                  {leaving && (
                    <td>{balance.owed != null && `${day(employee.lastDay)}: ${balance.owed.toFixed(2)} h`}</td>
                  )}
                  <td>
                    {balance.expiries.map(expiry => (
                      <div key={expiry.date}>
                        {day(expiry.date)}: {expiry.hoursLeft.toFixed(2)} h
                      </div>
                    ))}
                  </td>
                </tr>
              ))}
            </Fragment>
          ))}
        </tbody>
      </table>
    </main>
  );
}
