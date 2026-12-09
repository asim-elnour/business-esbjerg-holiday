import { useEffect, useState } from "react";
import { api, getErrorMessage, isExpired } from "../api.ts";
import type { CalendarRow, DayOffResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

// "2026-12-24", nafs bidayet el tawarikh elli btiji min el API ("2026-12-24T00:00:00").
// mish toISOString(): hadi bi UTC, w nuss el leil bi Danmark byirja yom la wara
function dateText(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
}

export function CalendarPage() {
  const { expire } = useAuth();
  const [rows, setRows] = useState<CalendarRow[]>([]);
  const [daysOff, setDaysOff] = useState<DayOffResponse[]>([]);
  const [error, setError] = useState("");

  // awwal yom bil shahr elli bnshufo, w bnibda bi hadha el shahr
  const [month, setMonth] = useState(() => {
    const today = new Date();
    return new Date(today.getFullYear(), today.getMonth(), 1);
  });

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  // el ijazat el rasmiya marra wahde, hiye nafsha la kol el shuhur
  useEffect(() => {
    api.settings.settingsGetDaysOff().then(setDaysOff).catch(showError);
  }, []);

  // kol ma el shahr yitghayyar. getMonth() byibda min 0, w el API min 1
  useEffect(() => {
    // iza el shahr tghayyar w jawab el shahr el qadim wisil mteakhkher, bnitjahalo
    let ignore = false;
    api.requests
      .requestsGetCalendar({ year: month.getFullYear(), month: month.getMonth() + 1 })
      .then(result => {
        if (!ignore) setRows(result);
      })
      .catch((error: unknown) => {
        if (!ignore) showError(error);
      });
    return () => {
      ignore = true;
    };
  }, [month]);

  // Date bizabbet el sana lahala: baad December byiji January
  function move(step: number) {
    setError("");
    // ma bnkhalli asami w ayyam el shahr el qadim taht el shahr el jdid
    setRows([]);
    setMonth(new Date(month.getFullYear(), month.getMonth() + step, 1));
  }

  // el yom 0 min el shahr el jay huwwe akhir yom bi hadha el shahr (28 la 31)
  const lastDay = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  const days: Date[] = [];
  for (let day = 1; day <= lastDay; day++) {
    days.push(new Date(month.getFullYear(), month.getMonth(), day));
  }

  // weekend aw ijaza rasmiya: ma fi shughl, fa ma had byighib
  function isOff(day: Date) {
    return day.getDay() === 0 || day.getDay() === 6 || daysOff.some(off => off.day.startsWith(dateText(day)));
  }

  function isAway(row: CalendarRow, day: Date) {
    return row.days.some(away => away.startsWith(dateText(day)));
  }

  return (
    <main>
      <h1>Calendar</h1>

      <p>
        <button onClick={() => move(-1)}>Previous</button>{" "}
        <strong>{month.toLocaleDateString("en", { month: "long", year: "numeric" })}</strong>{" "}
        <button onClick={() => move(1)}>Next</button>
      </p>

      {error && <p className="error">{error}</p>}

      {/* saff la kol mowazzaf w amud la kol yom, mitl el system el qadim */}
      <div className="calendar">
        <table>
          <thead>
            <tr>
              <th>Name</th>
              {days.map(day => (
                <th key={day.getDate()} className={isOff(day) ? "off" : undefined}>
                  {day.getDate()}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map(row => (
              <tr key={row.userId}>
                <td>{row.name}</td>
                {days.map(day => (
                  <td key={day.getDate()} className={isAway(row, day) ? "away" : isOff(day) ? "off" : undefined}>
                    {isAway(row, day) && "x"}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
          {/* kam wahad ghayib kol yom; qabl ma yiji el jawab ma bnhutt asfar ghalat */}
          {rows.length > 0 && (
            <tfoot>
              <tr>
                <th>Away</th>
                {days.map(day => (
                  <th key={day.getDate()} className={isOff(day) ? "off" : undefined}>
                    {rows.filter(row => isAway(row, day)).length}
                  </th>
                ))}
              </tr>
            </tfoot>
          )}
        </table>
      </div>
    </main>
  );
}
