import { useEffect, useState, type FormEvent } from "react";
import { accounts, api, dateText, day, daysOrHours, getErrorMessage, isExpired, kinds, showDay, statuses } from "../api.ts";
import type { BalanceResponse, RequestResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";
import { Modal } from "../Modal";

export function MyHolidayPage() {
  const { expire } = useAuth();
  const [balances, setBalances] = useState<BalanceResponse[]>([]);
  // null = el jawab lissa ma wisil, ashan "You haven't asked..." ma yiban ghalat
  const [requests, setRequests] = useState<RequestResponse[] | null>(null);
  const [error, setError] = useState("");
  // ghalat el tarikh byiban taht khanto
  const [dateError, setDateError] = useState("");

  // fadi = el saldo el yom bas
  const [date, setDate] = useState("");

  // el window el maftuh: "ask", "transfer" aw fadi
  const [modal, setModal] = useState("");
  // aw el ijaza elli bidna nilghiha: el window byfarji tawarikha qabl ma yibaat
  const [cancelling, setCancelling] = useState<RequestResponse | null>(null);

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

  async function loadRequests() {
    try {
      setRequests(await api.requests.requestsGetMine());
    } catch (error) {
      showError(error);
    }
  }

  // awwal marra, w kol ma el tarikh yitghayyar
  useEffect(() => {
    // lamma nktub el tarikh kol raqam bil sana byibaat talab, fa jawab el tarikh el qadim bnitjahalo
    let ignore = false;
    api.balances
      .balancesGetMine({ date: date || undefined })
      .then(result => {
        if (!ignore) setBalances(result);
      })
      .catch((error: unknown) => {
        if (ignore) return;
        if (isExpired(error)) expire();
        else setDateError(getErrorMessage(error));
      });
    return () => {
      ignore = true;
    };
  }, [date]);

  useEffect(() => {
    loadRequests();
  }, []);

  function openModal(name: string) {
    setError("");
    setModal(name);
  }

  // Cancel (aw Back), X aw Esc: el khanat btfadda, ashan el marra el jaye tibda nadife
  function closeModal() {
    setModal("");
    setCancelling(null);
    setError("");
    setAccount("weeks1to5");
    setFirstDay("");
    setLastDay("");
    setHours("");
  }

  async function handleAsk(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.requests.requestsAsk({ account, firstDay, lastDay });
      closeModal();
      // el talab el mustanni bihjiz saato, fa el saldo baad ayyamo byinzal
      setBalances(await api.balances.balancesGetMine({ date: date || undefined }));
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
      closeModal();
      await loadRequests();
    } catch (error) {
      showError(error);
    }
  }

  // el saldo ma byitghayyar illa lamma el muhasib yiqbal, fa bas el talabat
  async function handleCancel(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!cancelling) return;
    setError("");

    try {
      await api.requests.requestsAskCancel({ holidayId: cancelling.id });
      closeModal();
      await loadRequests();
    } catch (error) {
      showError(error);
    }
  }

  // talab el ilgha lissa byistanna el muhasib: ma fi zirr tani, w el server kaman byirfud el tani
  function cancelWaiting(holidayId: string) {
    return requests?.some(
      request => request.kind === "cancel" && request.cancelsId === holidayId && request.status === "waiting"
    );
  }

  // bas lal mowazzaf elli elo akhir yom
  const leaving = balances.some(balance => balance.owed != null);
  const today = dateText(new Date());

  return (
    <>
      <div className="head">
        <h1>My holiday</h1>
        <div className="actions">
          <button className="primary" onClick={() => openModal("ask")}>
            Ask for holiday
          </button>
          <button onClick={() => openModal("transfer")}>Transfer hours</button>
        </div>
      </div>

      <div className="body">
        {/* lamma fi window maftuh, el ghalat byiban gowwa */}
        {error && !modal && !cancelling && <p className="error">{error}</p>}

        <div className="filter">
          <label htmlFor="date">Balance on a date (empty = today)</label>
          <input
            id="date"
            type="date"
            value={date}
            onChange={event => {
              setDateError("");
              // ma bnkhalli arqam qadime taht tarikh jdid
              setBalances([]);
              setDate(event.target.value);
            }}
          />
        </div>
        {dateError && <p className="error">{dateError}</p>}

        <div className="table">
          <table>
            <thead>
              <tr>
                <th>Account</th>
                <th>Today</th>
                {date && <th>On {showDay(date)}</th>}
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
                        {showDay(expiry.date)}: {expiry.hoursLeft.toFixed(2)} h
                      </div>
                    ))}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <h2>My requests</h2>
        <div className="table">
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
              {requests?.map(request => (
                <tr key={request.id}>
                  <td>{kinds[request.kind] ?? request.kind}</td>
                  <td>{accounts[request.account] ?? request.account}</td>
                  <td>{daysOrHours(request)}</td>
                  <td>{statuses[request.status] ?? request.status}</td>
                  <td>
                    {/* bas ijaza maqbula lissa ma bdat; w iza el ilgha byistanna, el kalam makano byishrah leish */}
                    {request.kind === "holiday" &&
                      request.status === "approved" &&
                      day(request.firstDay) > today &&
                      (cancelWaiting(request.id) ? (
                        <span className="hint">Asked to cancel</span>
                      ) : (
                        <button
                          onClick={() => {
                            setError("");
                            setCancelling(request);
                          }}
                        >
                          Cancel
                        </button>
                      ))}
                  </td>
                </tr>
              ))}
              {requests?.length === 0 && (
                <tr>
                  <td className="empty" colSpan={5}>
                    You haven't asked for anything yet.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {modal === "ask" && (
        <Modal
          title="Ask for holiday"
          text="The accountant approves or declines it. Your hours are held while you wait."
          error={error}
          submit="Ask"
          onSubmit={handleAsk}
          onClose={closeModal}
        >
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
          <input id="lastDay" type="date" value={lastDay} onChange={event => setLastDay(event.target.value)} required />
        </Modal>
      )}

      {modal === "transfer" && (
        <Modal
          title="Transfer hours to the next period"
          text="They move from the period that ends first to the next one. The accountant approves or declines it."
          error={error}
          submit="Ask"
          onSubmit={handleTransfer}
          onClose={closeModal}
        >
          <label htmlFor="hours">Hours from weeks 1-5 (at most 1 week)</label>
          <input
            id="hours"
            type="number"
            step="0.01"
            value={hours}
            onChange={event => setHours(event.target.value)}
            required
          />
        </Modal>
      )}

      {/* el ilgha talab lal muhasib mitl el ijaza, fa el window byiswal awwal w byishrah shu byisir baadein */}
      {cancelling && (
        <Modal
          title="Cancel this holiday?"
          text="Your request will be sent to the accountant for approval. If approved, the holiday will be cancelled and the hours will be returned to your balance. If declined, the holiday will remain as scheduled."
          error={error}
          submit="Send"
          close="Back"
          onSubmit={handleCancel}
          onClose={closeModal}
        >
          <p>
            {accounts[cancelling.account] ?? cancelling.account} · {daysOrHours(cancelling)}
          </p>
        </Modal>
      )}
    </>
  );
}
