import { useEffect, useState, type FormEvent } from "react";
import { api, day, getErrorMessage, isExpired } from "../api.ts";
import type { ScheduleResponse, UserResponse, WorkWeek } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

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

  // el mowazzaf elli fatahna jadawlo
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

  // lamma yinfatah mowazzaf tani: bnfaddi el jadawel el qadime, w jawab el mowazzaf el qadim bnitjahalo
  useEffect(() => {
    if (!selected) return;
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
  }, [selected]);

  function handleEdit(employee: UserResponse) {
    setError("");
    setSelected(employee);
    setValidFrom("");
    setNewWeek(fullTime);
    setLastDay(day(employee.lastDay));
  }

  function handleClose() {
    setError("");
    setSelected(null);
  }

  async function handleAddSchedule(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    setError("");

    try {
      await api.users.usersAddSchedule({ userId: selected.id, validFrom, week: newWeek });
      setValidFrom("");
      setNewWeek(fullTime);
      setSchedules(await api.users.usersGetSchedules({ userId: selected.id }));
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
      clearForm();
      await loadUsers();
    } catch (error) {
      showError(error);
    }
  }

  function clearForm() {
    setEmail("");
    setName("");
    setPassword("");
    setRole("employee");
    setFirstDay("");
    setWeek(fullTime);
  }

  return (
    <main>
      <h1>Users</h1>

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
              <td>{person.role}</td>
              <td>{day(person.firstDay)}</td>
              <td>{day(person.lastDay)}</td>
              <td>
                {/* bas el mowazzaf elo jadwal w akhir yom */}
                {person.role === "employee" && <button onClick={() => handleEdit(person)}>Edit</button>}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {/* wahad bas: ya el mowazzaf elli fatahnah, ya form el user el jdid, ashan el ghalat yban taht el form */}
      {selected ? (
        <>
          <h2>{selected.name}</h2>
          <p>
            <button onClick={handleClose}>Close</button>
          </p>

          {/* kol el jadawel, hatta el qadime, ashan el history */}
          <table>
            <thead>
              <tr>
                <th>From</th>
                {weekdays.map(weekday => (
                  <th key={weekday.label}>{weekday.label}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {schedules.map(schedule => (
                <tr key={schedule.id}>
                  <td>{day(schedule.validFrom)}</td>
                  {weekdays.map(weekday => (
                    <td key={weekday.label}>
                      {schedule.week[weekday.from] &&
                        `${time(schedule.week[weekday.from])}-${time(schedule.week[weekday.to])}`}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>

          <form className="user-form" onSubmit={handleAddSchedule}>
            <h2>New schedule</h2>

            <label htmlFor="validFrom">From (a Monday)</label>
            <input
              id="validFrom"
              type="date"
              value={validFrom}
              onChange={event => setValidFrom(event.target.value)}
              required
            />

            <WeekInputs week={newWeek} setWeek={setNewWeek} />

            <button type="submit">Save</button>
          </form>

          {isOwner && (
            <form className="user-form" onSubmit={handleSetLastDay}>
              <h2>Last day</h2>

              <label htmlFor="lastDay">Last working day</label>
              <input
                id="lastDay"
                type="date"
                value={lastDay}
                onChange={event => setLastDay(event.target.value)}
                required
              />

              <button type="submit">Save</button>
            </form>
          )}
        </>
      ) : (
        isOwner && (
          <form className="user-form" onSubmit={handleCreate}>
            <h2>Add a user</h2>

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
              <option>employee</option>
              <option>accountant</option>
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

            <button type="submit">Save</button>
          </form>
        )
      )}

      {error && <p className="error">{error}</p>}
    </main>
  );
}
