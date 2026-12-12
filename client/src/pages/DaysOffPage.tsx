import { useEffect, useState, type FormEvent } from "react";
import { api, dateText, day, getErrorMessage, isExpired, showDay, whenAndWho } from "../api.ts";
import type { DayOffResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";
import { Modal } from "../Modal";

export function DaysOffPage() {
  const { expire } = useAuth();
  // null = el jawab lissa ma wisil, ashan "No days off yet." ma yiban ghalat
  const [daysOff, setDaysOff] = useState<DayOffResponse[] | null>(null);
  const [error, setError] = useState("");

  // window el zyade aw el yom elli bidna nimsaho
  const [adding, setAdding] = useState(false);
  const [deleting, setDeleting] = useState<DayOffResponse | null>(null);

  // el form lal yom el jdid
  const [offDay, setOffDay] = useState("");
  const [offName, setOffName] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function load() {
    try {
      setDaysOff(await api.settings.settingsGetDaysOff());
    } catch (error) {
      showError(error);
    }
  }

  useEffect(() => {
    load();
  }, []);

  // Cancel, X aw Esc: el khanat btfadda
  function closeModal() {
    setAdding(false);
    setDeleting(null);
    setError("");
    setOffDay("");
    setOffName("");
  }

  async function handleAdd(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.settings.settingsAddDayOff({ day: offDay, name: offName });
      closeModal();
      await load();
    } catch (error) {
      showError(error);
    }
  }

  async function handleDelete(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!deleting) return;
    setError("");

    try {
      await api.settings.settingsDeleteDayOff({ dayOffId: deleting.id });
      closeModal();
      await load();
    } catch (error) {
      showError(error);
    }
  }

  const today = dateText(new Date());

  return (
    <>
      <div className="head">
        <h1>Days off</h1>
        <div className="actions">
          <button
            className="primary"
            onClick={() => {
              setError("");
              setAdding(true);
            }}
          >
            Add a day off
          </button>
        </div>
      </div>

      <div className="body">
        {/* lamma fi window maftuh, el ghalat byiban gowwa */}
        {error && !adding && !deleting && <p className="error">{error}</p>}

        <div className="table">
          <table>
            <thead>
              <tr>
                <th>Day</th>
                <th>Name</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {daysOff?.map(dayOff => {
                // yom fat hasab ijazat qadime, fa ma byinmasah; w el mamsuh byidall hon maa imta w meen
                const passed = day(dayOff.day) < today;
                return (
                  <tr key={dayOff.id} className={passed || dayOff.deletedAt ? "past" : undefined}>
                    <td>{showDay(dayOff.day)}</td>
                    <td>{dayOff.name}</td>
                    {/* "Deleted ... by ..." tawil, fa byinkasar ala el telefon */}
                    <td className="wrap">
                      {dayOff.deletedAt ? (
                        `Deleted ${whenAndWho(dayOff.deletedAt, dayOff.deletedByName)}`
                      ) : passed ? (
                        "Passed"
                      ) : (
                        <button
                          onClick={() => {
                            setError("");
                            setDeleting(dayOff);
                          }}
                        >
                          Delete
                        </button>
                      )}
                    </td>
                  </tr>
                );
              })}
              {daysOff?.length === 0 && (
                <tr>
                  <td className="empty" colSpan={3}>
                    No days off yet.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {adding && (
        <Modal
          title="Add a day off"
          text="Nobody works on this day, so a holiday over it costs no hours."
          error={error}
          submit="Save"
          onSubmit={handleAdd}
          onClose={closeModal}
        >
          <label htmlFor="offDay">Day</label>
          <input id="offDay" type="date" value={offDay} onChange={event => setOffDay(event.target.value)} required />

          <label htmlFor="offName">Name</label>
          <input id="offName" value={offName} onChange={event => setOffName(event.target.value)} required />
        </Modal>
      )}

      {deleting && (
        <Modal
          title="Delete this day off?"
          error={error}
          submit="Delete"
          danger
          onSubmit={handleDelete}
          onClose={closeModal}
        >
          <p>
            {showDay(deleting.day)} {deleting.name} becomes a normal working day. A holiday over it will cost that day's
            hours.
          </p>
        </Modal>
      )}
    </>
  );
}
