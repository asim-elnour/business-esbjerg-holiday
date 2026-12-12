import { Fragment, useEffect, useState } from "react";
import { accounts, api, getErrorMessage, isExpired, showDay } from "../api.ts";
import type { EmployeeBalancesResponse } from "../api/Api";
import { useAuth } from "../auth/AuthProvider";

export function BalancesPage() {
  const { expire } = useAuth();
  // null = el jawab lissa ma wisil, ashan "No employees yet." ma yiban ghalat
  const [balances, setBalances] = useState<EmployeeBalancesResponse[] | null>(null);
  const [error, setError] = useState("");

  // 401: el token khilis, fa login min jdid; ghair heik risalet el server
  useEffect(() => {
    api.balances
      .balancesGetAll()
      .then(setBalances)
      .catch((error: unknown) => {
        if (isExpired(error)) expire();
        else setError(getErrorMessage(error));
      });
  }, []);

  // el amud bas iza fi mowazzaf elo akhir yom
  const leaving = balances?.some(employee => employee.lastDay != null);

  return (
    <>
      <div className="head">
        <h1>Balances</h1>
      </div>

      <div className="body">
        {error && <p className="error">{error}</p>}

        <div className="table">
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
              {/* saff la kol hsab, w el esm marra wahde la el saffein */}
              {balances?.map(employee => (
                <Fragment key={employee.userId}>
                  {employee.accounts.map((balance, index) => (
                    <tr key={balance.account}>
                      {index === 0 && <td rowSpan={employee.accounts.length}>{employee.name}</td>}
                      <td>{accounts[balance.account] ?? balance.account}</td>
                      <td>{balance.today.toFixed(2)} h</td>
                      {leaving && (
                        <td>{balance.owed != null && `${showDay(employee.lastDay)}: ${balance.owed.toFixed(2)} h`}</td>
                      )}
                      <td>
                        {balance.expiries.map(expiry => (
                          <div key={expiry.date}>
                            {showDay(expiry.date)}: {expiry.hoursLeft.toFixed(2)} h
                          </div>
                        ))}
                      </td>
                    </tr>
                  ))}
                </Fragment>
              ))}
              {balances?.length === 0 && (
                <tr>
                  <td className="empty" colSpan={4}>
                    No employees yet.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </>
  );
}
