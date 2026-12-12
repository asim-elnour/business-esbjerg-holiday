import { useEffect, useState, type FormEvent } from "react";
import { api, dateText, day, getErrorMessage, isExpired, showDay, whenAndWho } from "../api.ts";
import type { SettingResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";
import { Modal } from "../Modal";

// el asami elli bil database (schema.sql), w esmha lal nas, bi hadha el tartib
const rules: Record<string, string> = {
  full_time_hours: "Full-time hours a week",
  weeks1to5_days_per_month: "Holiday days earned a month (weeks 1-5)",
  week6_hours_per_month: "Week 6 hours earned a month (full time)",
  week6_enabled: "Earn week 6",
  transfer_enabled: "Allow transferring hours",
  notice_main_months: "Notice in months for summer holiday (May to September)",
  notice_other_months: "Notice in months for other holiday",
  main_holiday_days: "Summer holiday days",
};

// hadol 1 aw 0, fa byibanu Yes aw No
const yesNo = ["week6_enabled", "transfer_enabled"];

function valueText(setting: SettingResponse) {
  if (!yesNo.includes(setting.name)) return String(setting.value);
  return setting.value === 1 ? "Yes" : "No";
}

export function RulesPage() {
  const { expire } = useAuth();
  const [settings, setSettings] = useState<SettingResponse[]>([]);
  const [error, setError] = useState("");

  // el qanun elli window tabao maftuh, w el qeema el jaye elli bidna nimsaha
  const [changing, setChanging] = useState("");
  const [deleting, setDeleting] = useState<SettingResponse | null>(null);

  // el form lal qeema el jdide
  const [value, setValue] = useState("");
  const [validFrom, setValidFrom] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  function showError(error: unknown) {
    if (isExpired(error)) expire();
    else setError(getErrorMessage(error));
  }

  async function load() {
    try {
      setSettings(await api.settings.settingsGetSettings());
    } catch (error) {
      showError(error);
    }
  }

  useEffect(() => {
    load();
  }, []);

  const today = dateText(new Date());

  // kol qiyam el qanun, el aqdam awwal (el server byrattibhom)
  function valuesOf(name: string) {
    return settings.filter(setting => setting.name === name);
  }

  // bala el mamsuha: hadi btidall bil history bas
  function activeOf(name: string) {
    return valuesOf(name).filter(setting => !setting.deletedAt);
  }

  // el qeema elli shaghale el yom: akhir wahde bdat
  function nowOf(name: string) {
    return activeOf(name)
      .filter(setting => day(setting.validFrom) <= today)
      .at(-1);
  }

  function openChange(name: string) {
    setError("");
    setValue(yesNo.includes(name) ? "1" : "");
    setValidFrom("");
    setChanging(name);
  }

  function closeChange() {
    setChanging("");
    setError("");
  }

  // Cancel aw Delete byirjaa la window el qanun
  function closeDelete() {
    setDeleting(null);
    setError("");
  }

  async function handleAdd(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");

    try {
      await api.settings.settingsAddSetting({ name: changing, value: Number(value), validFrom });
      closeChange();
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
      await api.settings.settingsDeleteSetting({ settingId: deleting.id });
      closeDelete();
      await load();
    } catch (error) {
      showError(error);
    }
  }

  return (
    <>
      <div className="head">
        <h1>Holiday rules</h1>
      </div>

      <div className="body">
        {error && !changing && <p className="error">{error}</p>}
        <p className="hint">A new value counts from its date. The days before keep the old value, so the past never changes.</p>

        <div className="table">
          <table>
            <thead>
              <tr>
                <th>Rule</th>
                <th>Now</th>
                <th>Planned</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {Object.entries(rules).map(([name, label]) => {
                const now = nowOf(name);
                return (
                  <tr key={name}>
                    <td>{label}</td>
                    <td>{now && valueText(now)}</td>
                    <td>
                      {/* kol qeema jaye bi satr la halo */}
                      {activeOf(name)
                        .filter(setting => day(setting.validFrom) > today)
                        .map(setting => (
                          <div key={setting.id}>
                            {valueText(setting)} from {showDay(setting.validFrom)}
                          </div>
                        ))}
                    </td>
                    <td>
                      <button onClick={() => openChange(name)}>Change</button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {/* window wahad bas: el masih byitlaa makan window el qanun, w baado byirjaa */}
      {deleting ? (
        <Modal
          key="delete"
          title="Delete the planned change?"
          error={error}
          submit="Delete"
          danger
          onSubmit={handleDelete}
          onClose={closeDelete}
        >
          <p>
            {rules[deleting.name]} will not change to {valueText(deleting)} on {showDay(deleting.validFrom)}.
          </p>
        </Modal>
      ) : changing ? (
        <Modal
          key="change"
          title={rules[changing] ?? changing}
          text="A new value counts from its date. The values before it stay as they were."
          error={error}
          submit="Save"
          onSubmit={handleAdd}
          onClose={closeChange}
        >
          {/* kol el qiyam, hatta elli khilset, ashan el history */}
          <h3>Values so far</h3>
          <div className="table">
            <table>
              <thead>
                <tr>
                  <th>From</th>
                  <th>Value</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {valuesOf(changing).map(setting => {
                  const status = setting.deletedAt
                    ? `Deleted ${whenAndWho(setting.deletedAt, setting.deletedByName)}`
                    : day(setting.validFrom) > today
                      ? "Planned"
                      : setting === nowOf(changing)
                        ? "Now"
                        : "Ended";
                  return (
                    <tr key={setting.id} className={status === "Ended" || setting.deletedAt ? "past" : undefined}>
                      <td>{showDay(setting.validFrom)}</td>
                      <td>{valueText(setting)}</td>
                      {/* "Deleted ... by ..." tawil, fa byinkasar la satrein bala ma yitlaa barra el window */}
                      <td className="wrap">
                        {status}
                        {/* bas el jaye byinmasah: el ayyam elli fatat hasabat bil qadime */}
                        {status === "Planned" && (
                          <>
                            {" "}
                            <button
                              type="button"
                              onClick={() => {
                                setError("");
                                setDeleting(setting);
                              }}
                            >
                              Delete
                            </button>
                          </>
                        )}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <h3>New value</h3>
          <label htmlFor="value">Value</label>
          {yesNo.includes(changing) ? (
            <select id="value" value={value} onChange={event => setValue(event.target.value)}>
              <option value="1">Yes</option>
              <option value="0">No</option>
            </select>
          ) : (
            <input
              id="value"
              type="number"
              step="any"
              value={value}
              onChange={event => setValue(event.target.value)}
              required
            />
          )}

          <label htmlFor="validFrom">From</label>
          <input
            id="validFrom"
            type="date"
            value={validFrom}
            onChange={event => setValidFrom(event.target.value)}
            required
          />
        </Modal>
      ) : null}
    </>
  );
}
