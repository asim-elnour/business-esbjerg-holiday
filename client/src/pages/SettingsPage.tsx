import { useEffect, useState, type FormEvent } from "react";
import { api, day, getErrorMessage, isExpired } from "../api.ts";
import type { DayOffResponse, SettingResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

export function SettingsPage() {
  const { expire } = useAuth();
  const [settings, setSettings] = useState<SettingResponse[]>([]);
  const [daysOff, setDaysOff] = useState<DayOffResponse[]>([]);
  const [error, setError] = useState("");

  // el form lal qeema el jdide
  const [settingName, setSettingName] = useState("");
  const [value, setValue] = useState("");
  const [validFrom, setValidFrom] = useState("");

  // el form lal ijaza el rasmiya
  const [offDay, setOffDay] = useState("");
  const [offName, setOffName] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function load() {
    try {
      setSettings(await api.settings.settingsGetSettings());
      setDaysOff(await api.settings.settingsGetDaysOff());
    } catch (error) {
      showError(error);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function handleAddSetting(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.settings.settingsAddSetting({ name: settingName, value: Number(value), validFrom });
      setSettingName("");
      setValue("");
      setValidFrom("");
      await load();
    } catch (error) {
      showError(error);
    }
  }

  async function handleAddDayOff(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.settings.settingsAddDayOff({ day: offDay, name: offName });
      setOffDay("");
      setOffName("");
      await load();
    } catch (error) {
      showError(error);
    }
  }

  // kol esm marra wahde; el asami min el database, mish maktube hon
  const names = [...new Set(settings.map(setting => setting.name))];

  return (
    <main>
      <h1>Settings</h1>

      {/* qeema jdide btibda min tarikha, w el qadime btidall lal ayyam elli qablo */}
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Value</th>
            <th>Valid from</th>
          </tr>
        </thead>
        <tbody>
          {settings.map(setting => (
            <tr key={setting.id}>
              <td>{setting.name}</td>
              <td>{setting.value}</td>
              <td>{day(setting.validFrom)}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2>Days off</h2>
      <table>
        <thead>
          <tr>
            <th>Day</th>
            <th>Name</th>
          </tr>
        </thead>
        <tbody>
          {daysOff.map(dayOff => (
            <tr key={dayOff.id}>
              <td>{day(dayOff.day)}</td>
              <td>{dayOff.name}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <form className="user-form" onSubmit={handleAddSetting}>
        <h2>Add a value</h2>

        <label htmlFor="settingName">Setting</label>
        <select id="settingName" value={settingName} onChange={event => setSettingName(event.target.value)} required>
          <option value="">Pick a setting</option>
          {names.map(name => (
            <option key={name}>{name}</option>
          ))}
        </select>

        <label htmlFor="value">Value</label>
        <input
          id="value"
          type="number"
          step="any"
          value={value}
          onChange={event => setValue(event.target.value)}
          required
        />

        <label htmlFor="validFrom">Valid from</label>
        <input
          id="validFrom"
          type="date"
          value={validFrom}
          onChange={event => setValidFrom(event.target.value)}
          required
        />

        <button type="submit">Save</button>
      </form>

      <form className="user-form" onSubmit={handleAddDayOff}>
        <h2>Add a day off</h2>

        <label htmlFor="offDay">Day</label>
        <input id="offDay" type="date" value={offDay} onChange={event => setOffDay(event.target.value)} required />

        <label htmlFor="offName">Name</label>
        <input id="offName" value={offName} onChange={event => setOffName(event.target.value)} required />

        <button type="submit">Save</button>
      </form>

      {/* taht el forms, ashan yban janb zirr el Save */}
      {error && <p className="error">{error}</p>}
    </main>
  );
}
