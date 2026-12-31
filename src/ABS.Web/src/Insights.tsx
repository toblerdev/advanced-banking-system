import { Brain, Landmark, MessageCircle, RefreshCw, Sparkles, TrendingUp } from 'lucide-react'
import type { Balance } from './balances'

export function Insights({
  name,
  totals,
  refresh,
  refreshed,
}: {
  name: string
  totals: Balance[]
  refresh: () => void
  refreshed: boolean
}) {
  const single = totals.length === 1 ? totals[0] : null
  const opportunities = single?.positiveSavings && single.currency === 'USD' && single.share !== null
  return (
    <aside aria-label="Simulated intelligence">
      <section className="card ai brief">
        <div className="sectionTitle">
          <span className="tile">
            <Sparkles />
          </span>
          <div>
            <h2>Customer briefing</h2>
            <div className="sub">ToblerIQ Intelligence · Simulated</div>
          </div>
        </div>
        <p>
          {!totals.length ? (
            'No published accounts are available for this briefing.'
          ) : single ? (
            <>
              {name} has <strong>{single.total}</strong> in published deposits.
              {single.share !== null && (
                <>
                  {' '}
                  Savings account for <strong>{single.share}%</strong> of the total.
                </>
              )}
            </>
          ) : (
            'Published deposits span multiple currencies. Review each currency separately.'
          )}
        </p>
      </section>
      <section className="card ai intel">
        <div className="sectionTitle">
          <span className="tile">
            <Brain />
          </span>
          <div>
            <h2>Relationship Intelligence</h2>
            <div className="sub">Simulated conversation guidance</div>
          </div>
        </div>
        {opportunities ? (
          <>
            <div className="idea">
              <div className="row between">
                <h3 className="row">
                  <Landmark /> Certificate of Deposit
                </h3>
                <span className="match">Explore</span>
              </div>
              <p>Discuss a fixed term for savings the customer can set aside.</p>
              <div className="quote">
                <b>
                  <MessageCircle /> Conversation starter
                </b>
                “How much of your savings could you set aside for 6–12 months?”
              </div>
            </div>
            <div className="idea">
              <div className="row between">
                <h3 className="row">
                  <TrendingUp /> Money Market Account
                </h3>
                <span className="match alt">Potential match</span>
              </div>
              <p>Discuss earning interest while keeping funds accessible.</p>
              <div className="quote">
                <b>
                  <MessageCircle /> Conversation starter
                </b>
                “How often do you need access to your savings?”
              </div>
            </div>
          </>
        ) : (
          <div className="idea">
            <h3>Start with the customer’s goals</h3>
            <p>There is no product suggestion for this view.</p>
            <div className="quote">
              <b>
                <MessageCircle /> Conversation starter
              </b>
              “What would you like your accounts to help you do?”
            </div>
          </div>
        )}
        <button className="primary" onClick={refresh}>
          <RefreshCw />
          Refresh relationship analysis
        </button>
        <div className="fine" role="status">
          {refreshed && 'Refreshed. '}Simulated insights · Verify product suitability and eligibility.
        </div>
      </section>
    </aside>
  )
}
