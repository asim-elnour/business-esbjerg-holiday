import { useEffect, useState, type FormEvent } from "react";
import { api, getErrorMessage, isExpired } from "../api.ts";
import type { BalanceResponse, RequestResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

// el hsabat bnafs el kalimat elli bil API, w esmhom lal nas
const accounts: Record<string, string> = { weeks1to5: "Weeks 1-5", week6: "Week 6" };

// el tarikh bas bala el saa: "2026-12-07T00:00:00" btsir "2026-12-07"
function day(value: string | null | undefined) {
  return value?.slice(0, 10) ?? "";
}

export function MyHolidayPage() {
  const { expire } = useAuth();
  const [balances, setBalances] = useState<BalanceResponse[]>([]);
  const [requests, setRequests] = useState<RequestResponse[]>([]);
  const [error, setError] = useState("");

  // fadi = el saldo el yom bas
  const [date, setDate] = useState("");

  // el form lal ijaza
  const [account, setAccount] = useState("weeks1to5");
  const [firstDay, setFirstDay] = useState("");
  const [lastDay, setLastDay] = useState("");

  // el form lal naql
  const [hours, setHours] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function loadBalances() {
    try {
      setBalances(await api.balances.balancesGetMine({ date: date || undefined }));
    } catch (error) {
      showError(error);
    }
  }

  async function loadRequests() {
    try {
      setRequests(await api.requests.requestsGetMine());
    } catch (error) {
      showError(error);
    }
  }

  // awwal marra, w kol ma el tarikh yitghayyar
  useEffect(() => {
    loadBalances();
  }, [date]);

  useEffect(() => {
    loadRequests();
  }, []);

  async function handleAsk(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.requests.requestsAsk({ account, firstDay, lastDay });
      setFirstDay("");
      setLastDay("");
      // el talab el mustanni bihjiz saato, fa el saldo baad ayyamo byinzal
      await loadBalances();
      await loadRequests();
    } catch (error) {
      showError(error);
    }
  }

  // el saldo ma byitghayyar illa lamma el muhasib yiqbal, fa bas el talabat
  async function handleCancel(holidayId: string) {
    setError("");

    try {
      await api.requests.requestsAskCancel({ holidayId });
      await loadRequests();
    } catch (error) {
      showError(error);
    }
  }

  async function handleTransfer(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.requests.requestsAskTransfer({ hours: Number(hours) });
      setHours("");
      await loadRequests();
    } catch (error) {
      showError(error);
    }
  }

  // bas lal mowazzaf elli elo akhir yom
  const leaving = balances.some(balance => balance.owed != null);

  return (
    <main>
      <h1>My holiday</h1>

      <label htmlFor="date">Balance on a date (empty = today)</label>
      <input
        id="date"
        type="date"
        value={date}
        onChange={event => {
          setError("");
          // ma bnkhalli arqam qadime taht tarikh jdid
          setBalances([]);
          setDate(event.target.value);
        }}
      />

      <table>
        <thead>
          <tr>
            <th>Account</th>
            <th>Today</th>
            {date && <th>On {date}</th>}
            {leaving && <th>Left on your last day</th>}
            <th>Left when it expires</th>
          </tr>
        </thead>
        <tbody>
          {balances.map(balance => (
            <tr key={balance.account}>
              <td>{accounts[balance.account] ?? balance.account}</td>
              <td>{balance.today.toFixed(2)} h</td>
              {date && <td>{balance.onDate.toFixed(2)} h</td>}
              {leaving && <td>{balance.owed?.toFixed(2)} h</td>}
              <td>
                {balance.expiries.map(expiry => (
                  <div key={expiry.date}>
                    {day(expiry.date)}: {expiry.hoursLeft.toFixed(2)} h
                  </div>
                ))}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2>My requests</h2>
      <table>
        <thead>
          <tr>
            <th>What</th>
            <th>Account</th>
            <th>Days or hours</th>
            <th>Status</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {requests.map(request => (
            <tr key={request.id}>
              <td>{request.kind}</td>
              <td>{accounts[request.account] ?? request.account}</td>
              <td>
                {request.kind === "transfer"
                  ? `${request.hours?.toFixed(2)} h`
                  : `${day(request.firstDay)} to ${day(request.lastDay)}`}
              </td>
              <td>{request.status}</td>
              <td>
                {/* bas el ijaza el maqbula; iza bdat el server biqul */}
                {request.kind === "holiday" && request.status === "approved" && (
                  <button onClick={() => handleCancel(request.id)}>Ask to cancel</button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {error && <p className="error">{error}</p>}

      <form className="user-form" onSubmit={handleAsk}>
        <h2>Ask for holiday</h2>

        <label htmlFor="account">Account</label>
        <select id="account" value={account} onChange={event => setAccount(event.target.value)}>
          {Object.entries(accounts).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </select>

        <label htmlFor="firstDay">First day</label>
        <input
          id="firstDay"
          type="date"
          value={firstDay}
          onChange={event => setFirstDay(event.target.value)}
          required
        />

        <label htmlFor="lastDay">Last day</label>
        <input
          id="lastDay"
          type="date"
          value={lastDay}
          onChange={event => setLastDay(event.target.value)}
          required
        />

        <button type="submit">Ask</button>
      </form>

      <form className="user-form" onSubmit={handleTransfer}>
        <h2>Move hours to the next period</h2>

        <label htmlFor="hours">Hours from weeks 1-5, at most 1 week</label>
        <input
          id="hours"
          type="number"
          step="0.01"
          value={hours}
          onChange={event => setHours(event.target.value)}
          required
        />

        <button type="submit">Ask to transfer</button>
      </form>
    </main>
  );
}
