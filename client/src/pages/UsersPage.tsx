import { useEffect, useState, type FormEvent } from "react";
import { api, day, getErrorMessage, isExpired, roles, showDay, whenAndWho } from "../api.ts";
import type { ScheduleResponse, UserResponse, WorkWeek } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";
import { Modal } from "../Modal";

// el khams ayyam marra wahde, w el form wel jadwal byimshu aleiha
const weekdays: { label: string; from: keyof WorkWeek; to: keyof WorkWeek }[] = [
  { label: "Monday", from: "mondayFrom", to: "mondayTo" },
  { label: "Tuesday", from: "tuesdayFrom", to: "tuesdayTo" },
  { label: "Wednesday", from: "wednesdayFrom", to: "wednesdayTo" },
  { label: "Thursday", from: "thursdayFrom", to: "thursdayTo" },
  { label: "Friday", from: "fridayFrom", to: "fridayTo" },
];

// dawam kamel bil sharike (37 saa), ashan ma nktub kol el saat kol marra
const fullTime: WorkWeek = {
  mondayFrom: "08:00", mondayTo: "15:30",
  tuesdayFrom: "08:00", tuesdayTo: "15:30",
  wednesdayFrom: "08:00", wednesdayTo: "15:30",
  thursdayFrom: "08:00", thursdayTo: "15:30",
  fridayFrom: "08:00", fridayTo: "15:00",
};

// el API byibaat "08:00:00", w el saa wel daqiqa bikaffu
function time(value: string | null | undefined) {
  return value?.slice(0, 5) ?? "";
}

interface WeekInputsProps {
  week: WorkWeek;
  setWeek: (week: WorkWeek) => void;
}

// nafs el khanat la user jdid w la jadwal jdid
function WeekInputs({ week, setWeek }: WeekInputsProps) {
  return (
    <>
      <label>Work hours (empty = no work that day)</label>
      {weekdays.map(weekday => (
        <div key={weekday.label} className="times">
          <span>{weekday.label}</span>
          {/* fadi = null, w el server byifham innu ma fi shughl hadha el yom */}
          <input
            type="time"
            aria-label={`${weekday.label} from`}
            value={week[weekday.from] ?? ""}
            onChange={event => setWeek({ ...week, [weekday.from]: event.target.value || null })}
          />
          <input
            type="time"
            aria-label={`${weekday.label} to`}
            value={week[weekday.to] ?? ""}
            onChange={event => setWeek({ ...week, [weekday.to]: event.target.value || null })}
          />
        </div>
      ))}
    </>
  );
}

export function UsersPage() {
  const { user, expire } = useAuth();
  const [users, setUsers] = useState<UserResponse[]>([]);
  const [error, setError] = useState("");

  // el window el maftuh ("add", "week", "last-day" aw fadi), w el mowazzaf elli fatahnalo
  const [modal, setModal] = useState("");
  const [selected, setSelected] = useState<UserResponse | null>(null);
  const [schedules, setSchedules] = useState<ScheduleResponse[]>([]);

  // el form lal jadwal el jdid
  const [validFrom, setValidFrom] = useState("");
  const [newWeek, setNewWeek] = useState(fullTime);

  // el form lal akhir yom
  const [lastDay, setLastDay] = useState("");

  // el form lal user el jdid
  const [email, setEmail] = useState("");
  const [name, setName] = useState("");
  const [password, setPassword] = useState("");
  const [role, setRole] = useState("employee");
  const [firstDay, setFirstDay] = useState("");
  const [week, setWeek] = useState(fullTime);

  // el muhasib bas el jadawel; el system owner kaman byidif nas w byhutt akhir yom
  const isOwner = user?.role === "owner";

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function loadUsers() {
    try {
      setUsers(await api.users.usersGetAll());
    } catch (error) {
      showError(error);
    }
  }

  useEffect(() => {
    loadUsers();
  }, []);

  // window el jadawel: bnfaddi el qadime, w jawab el mowazzaf el qadim bnitjahalo
  useEffect(() => {
    if (modal !== "week" || !selected) return;
    let ignore = false;
    setSchedules([]);
    api.users
      .usersGetSchedules({ userId: selected.id })
      .then(result => {
        if (!ignore) setSchedules(result);
      })
      .catch((error: unknown) => {
        if (!ignore) showError(error);
      });
    return () => {
      ignore = true;
    };
  }, [modal, selected]);

  function openModal(name: string, person: UserResponse | null) {
    setError("");
    setSelected(person);
    setLastDay(day(person?.lastDay));
    setModal(name);
  }

  // Cancel, X aw Esc: kol el khanat btfadda, ashan el marra el jaye tibda nadife
  function closeModal() {
    setModal("");
    setSelected(null);
    setError("");
    setValidFrom("");
    setNewWeek(fullTime);
    setLastDay("");
    setEmail("");
    setName("");
    setPassword("");
    setRole("employee");
    setFirstDay("");
    setWeek(fullTime);
  }

  async function handleAddSchedule(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    setError("");

    try {
      await api.users.usersAddSchedule({ userId: selected.id, validFrom, week: newWeek });
      closeModal();
    } catch (error) {
      showError(error);
    }
  }

  async function handleSetLastDay(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    setError("");

    try {
      await api.users.usersSetLastDay({ userId: selected.id, lastDay });
      closeModal();
      await loadUsers();
    } catch (error) {
      showError(error);
    }
  }

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      // el muhasib ma elo jadwal, w el server byirfod iza baatna wahad
      await api.users.usersCreate({ email, name, password, role, firstDay, week: role === "employee" ? week : null });
      closeModal();
      await loadUsers();
    } catch (error) {
      showError(error);
    }
  }

  return (
    <>
      <div className="head">
        <h1>Users</h1>
        {isOwner && (
          <div className="actions">
            <button className="primary" onClick={() => openModal("add", null)}>
              Add a user
            </button>
          </div>
        )}
      </div>

      <div className="body">
        {/* lamma fi window maftuh, el ghalat byiban gowwa */}
        {error && !modal && <p className="error">{error}</p>}

        <div className="table">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Role</th>
                <th>First day</th>
                <th>Last day</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {users.map(person => (
                <tr key={person.id}>
                  <td>{person.name}</td>
                  <td>{person.email}</td>
                  <td>{roles[person.role] ?? person.role}</td>
                  <td>{showDay(person.firstDay)}</td>
                  <td>{showDay(person.lastDay)}</td>
                  <td>
                    {/* bas el mowazzaf elo jadwal w akhir yom */}
                    {person.role === "employee" && (
                      <>
                        <button onClick={() => openModal("week", person)}>Work week</button>
                        {isOwner && (
                          <>
                            {" "}
                            <button onClick={() => openModal("last-day", person)}>Last day</button>
                          </>
                        )}
                      </>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {modal === "add" && (
        <Modal
          title="Add a user"
          text="They log in with this email and password. Only employees have work hours."
          error={error}
          submit="Save"
          onSubmit={handleCreate}
          onClose={closeModal}
        >
          <label htmlFor="email">Email</label>
          <input id="email" type="email" value={email} onChange={event => setEmail(event.target.value)} required />

          <label htmlFor="name">Name</label>
          <input id="name" value={name} onChange={event => setName(event.target.value)} required />

          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            autoComplete="new-password"
            value={password}
            onChange={event => setPassword(event.target.value)}
            required
          />

          <label htmlFor="role">Role</label>
          <select id="role" value={role} onChange={event => setRole(event.target.value)}>
            <option value="employee">Employee</option>
            <option value="accountant">Accountant</option>
          </select>

          <label htmlFor="firstDay">First day</label>
          <input
            id="firstDay"
            type="date"
            value={firstDay}
            onChange={event => setFirstDay(event.target.value)}
            required
          />

          {role === "employee" && <WeekInputs week={week} setWeek={setWeek} />}
        </Modal>
      )}

      {modal === "week" && selected && (
        <Modal
          title={`Work week: ${selected.name}`}
          text="A new work week starts on a Monday. The weeks before it stay as they were."
          wide
          error={error}
          submit="Save"
          onSubmit={handleAddSchedule}
          onClose={closeModal}
        >
          {/* kol el jadawel, hatta el qadime, ashan el history */}
          <h3>Work weeks so far</h3>
          <div className="table">
            <table>
              <thead>
                <tr>
                  <th>From</th>
                  {weekdays.map(weekday => (
                    <th key={weekday.label}>{weekday.label}</th>
                  ))}
                  <th>Added</th>
                </tr>
              </thead>
              <tbody>
                {schedules.map(schedule => (
                  <tr key={schedule.id}>
                    <td>{showDay(schedule.validFrom)}</td>
                    {weekdays.map(weekday => (
                      <td key={weekday.label}>
                        {schedule.week[weekday.from] &&
                          `${time(schedule.week[weekday.from])}-${time(schedule.week[weekday.to])}`}
                      </td>
                    ))}
                    {/* el muhasib wel system owner tnenhom bizidu, fa meen w imta */}
                    <td className="wrap">{whenAndWho(schedule.createdAt, schedule.createdByName)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <h3>New work week</h3>
          <label htmlFor="validFrom">From (a Monday)</label>
          <input
            id="validFrom"
            type="date"
            value={validFrom}
            onChange={event => setValidFrom(event.target.value)}
            required
          />

          <WeekInputs week={newWeek} setWeek={setNewWeek} />
        </Modal>
      )}

      {modal === "last-day" && selected && (
        <Modal
          title={`Last day: ${selected.name}`}
          text="They earn no more holiday after this day. The accountant sees the hours left on that day."
          error={error}
          submit="Save"
          onSubmit={handleSetLastDay}
          onClose={closeModal}
        >
          <label htmlFor="lastDay">Last working day</label>
          <input id="lastDay" type="date" value={lastDay} onChange={event => setLastDay(event.target.value)} required />
        </Modal>
      )}
    </>
  );
}
