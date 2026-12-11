import { useEffect, useState } from "react";
import { api, dateText, getErrorMessage, isExpired } from "../api.ts";
import type { CalendarRow, DayOffResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

export function CalendarPage() {
  const { expire } = useAuth();
  // null = el jawab lissa ma wisil, ashan "Nobody works here..." ma yiban ghalat
  const [rows, setRows] = useState<CalendarRow[] | null>(null);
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
    setRows(null);
    setMonth(new Date(month.getFullYear(), month.getMonth() + step, 1));
  }

  // el yom 0 min el shahr el jay huwwe akhir yom bi hadha el shahr (28 la 31)
  const lastDay = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  const days: Date[] = [];
  for (let day = 1; day <= lastDay; day++) {
    days.push(new Date(month.getFullYear(), month.getMonth(), day));
  }

  // weekend aw ijaza rasmiya: ma fi shughl, fa ma had byighib. el yom el mamsuh rijaa yom shughl
  function isOff(day: Date) {
    return (
      day.getDay() === 0 ||
      day.getDay() === 6 ||
      daysOff.some(off => !off.deletedAt && off.day.startsWith(dateText(day)))
    );
  }

  function isAway(row: CalendarRow, day: Date) {
    return row.days.some(away => away.startsWith(dateText(day)));
  }

  return (
    <>
      <div className="head">
        <h1>Calendar</h1>
        <div className="actions">
          <button onClick={() => move(-1)}>Previous</button>
          <strong className="month">{month.toLocaleDateString("en", { month: "long", year: "numeric" })}</strong>
          <button onClick={() => move(1)}>Next</button>
        </div>
      </div>

      <div className="body">
        {error && <p className="error">{error}</p>}

        {/* saff la kol mowazzaf w amud la kol yom, mitl el system el qadim */}
        <div className="table calendar">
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
              {rows?.map(row => (
                <tr key={row.userId}>
                  <td>{row.name}</td>
                  {days.map(day => (
                    <td key={day.getDate()} className={isAway(row, day) ? "away" : isOff(day) ? "off" : undefined}>
                      {isAway(row, day) && "x"}
                    </td>
                  ))}
                </tr>
              ))}
              {rows?.length === 0 && (
                <tr>
                  <td className="empty" colSpan={days.length + 1}>
                    Nobody works here this month.
                  </td>
                </tr>
              )}
            </tbody>
            {/* kam wahad ghayib kol yom; qabl ma yiji el jawab ma bnhutt asfar ghalat */}
            {rows && rows.length > 0 && (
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
      </div>
    </>
  );
}
