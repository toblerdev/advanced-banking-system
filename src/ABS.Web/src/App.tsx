import { useEffect, useRef, useState } from 'react'
import {
  BookOpen,
  Brain,
  ChevronDown,
  CircleAlert,
  CircleCheck,
  CircleHelp,
  CircleUser,
  LayoutDashboard,
  LoaderCircle,
  PiggyBank,
  Search,
  ShieldCheck,
  Users,
  Wallet,
  X,
} from 'lucide-react'
import { Insights } from './Insights'
import { balances, type Balance } from './balances'
import { accounts, detail, errorMessage, search, validSearch, type Customer, type Link } from './inquiry'

type State<T> =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; data: T }

function Feedback({ state, retry }: { state: State<unknown>; retry: () => void }) {
  if (state.status === 'loading')
    return (
      <p className="feedback" role="status">
        <LoaderCircle className="spin" />
        Loading…
      </p>
    )
  if (state.status === 'error')
    return (
      <div className="feedback error" role="alert">
        <CircleAlert />
        <span>{state.message}</span>
        <button onClick={retry}>Retry</button>
      </div>
    )
  return null
}

function Avatar({ name }: { name: string }) {
  return (
    <span className="avatar" aria-hidden="true">
      {name
        .split(' ')
        .map((part) => part[0])
        .slice(0, 2)
        .join('')}
    </span>
  )
}

const statuses: Record<string, string> = {
  PE: 'Pending',
  OP: 'Open',
  DO: 'Dormant',
  CL: 'Closed',
  CA: 'Cancelled',
}
function Summary({ amount }: { amount: Balance }) {
  const { total, checking, savings, currency, share } = amount
  return (
    <div>
      <div className="balance">
        <div>
          <div className="muted">Total published balance</div>
          <div className="amount">{total}</div>
          <div className="muted">{currency} · Deposit accounts</div>
        </div>
        {share !== null && (
          <div
            className="ring"
            style={{ background: 'conic-gradient(#1b46e6 0 ' + (100 - share) + '%,#00b4cc 0)' }}
          >
            <div>
              <span>{share}%</span>
              <small>Savings</small>
            </div>
          </div>
        )}
      </div>
      <div className="totals">
        <div className="total">
          <div className="row">
            <Wallet /> Checking
          </div>
          <strong>{checking}</strong>
        </div>
        <div className="total">
          <div className="row">
            <PiggyBank /> Savings
          </div>
          <strong>{savings}</strong>
        </div>
      </div>
    </div>
  )
}

function AccountList({ links }: { links: Link[] }) {
  if (!links.length)
    return (
      <p className="feedback" role="status">
        No accounts are published for this customer.
      </p>
    )
  return (
    <div className="accounts">
      <h2>
        Associated accounts <span className="number">{links.length}</span>
      </h2>
      <table>
        <thead>
          <tr>
            <th>Account</th>
            <th>Ownership</th>
            <th>Status</th>
            <th>Balance</th>
          </tr>
        </thead>
        <tbody>
          {links.map(({ account: a, roleCode }) => (
            <tr key={a.accountNumber}>
              <td>
                <b>{a.accountType}</b>
                <small>{a.accountNumber}</small>
              </td>
              <td>{roleCode === 'PRIMARY_OWNER' ? 'Primary owner' : 'Joint owner'}</td>
              <td>
                <span className={a.accountStatusCode === 'OP' ? 'row green' : ''}>
                  {statuses[a.accountStatusCode] ?? 'Unknown'}
                </span>
              </td>
              <td>
                <b>{a.currentBalance}</b>
                <small>{a.currencyCode}</small>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

type Tab = 'Overview' | 'Accounts'
function Profile({
  number,
  tab,
  setTab,
  setLabel,
  setResults,
}: {
  number: string
  tab: Tab
  setTab: (tab: Tab) => void
  setLabel: (value: string) => void
  setResults: (value: null) => void
}) {
  const [person, setPerson] = useState<State<Customer>>({ status: 'loading' })
  const [links, setLinks] = useState<State<Link[]>>({ status: 'loading' })
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller

    async function load() {
      try {
        const data = await detail(number, signal)
        if (signal.aborted) return
        setPerson({ status: 'ready', data })
        setLabel(data.displayName + ' — ' + number)
      } catch (error) {
        if (!signal.aborted) {
          setLabel('')
          setResults(null)
          setPerson({ status: 'error', message: errorMessage(error) })
        }
        return
      }
      try {
        const data = await accounts(number, signal)
        if (!signal.aborted) setLinks({ status: 'ready', data })
      } catch (error) {
        if (!signal.aborted) setLinks({ status: 'error', message: errorMessage(error) })
      }
    }
    void load()
    return () => controller.abort()
  }, [number, attempt, setLabel, setResults])

  function retry() {
    setPerson({ status: 'loading' })
    setLinks({ status: 'loading' })
    setAttempt(attempt + 1)
  }
  const c = person.status === 'ready' ? person.data : null
  const totals = links.status === 'ready' ? balances(links.data) : []
  return (
    <div className="grid">
      <section className="card profile" aria-label="Selected customer">
        <Feedback state={person} retry={retry} />
        {c && (
          <>
            <div className="row between">
              <div className="row">
                <Avatar name={c.displayName} />
                <div>
                  <h2 className="name">{c.displayName}</h2>
                  <div className="muted">Customer #{c.customerNumber}</div>
                </div>
              </div>
              <span className={c.customerStatusId === 2 ? 'row green' : 'muted'}>
                {c.customerStatusId === 2 && <CircleCheck />}
                {['Unknown', 'Pending', 'Active', 'Inactive', 'Deceased'][c.customerStatusId] ??
                  'Unknown'}
              </span>
            </div>
            <div className="tabs">
              {(['Overview', 'Accounts'] as const).map((t) => (
                <button
                  key={t}
                  aria-pressed={tab === t}
                  className={tab === t ? 'on' : ''}
                  onClick={() => setTab(t)}
                >
                  {t}
                </button>
              ))}
            </div>
            <Feedback state={links} retry={retry} />
            {links.status === 'ready' && (
              <>
                {tab === 'Overview' &&
                  totals.map((amount) => <Summary key={amount.currency} amount={amount} />)}
                <AccountList links={links.data} />
              </>
            )}
          </>
        )}
      </section>
      {c && links.status === 'ready' ? (
        <Insights name={c.displayName} totals={totals} refresh={retry} refreshed={attempt > 0} />
      ) : (
        <aside className="card ai">
          <h2 className="row">
            <Brain /> Relationship Intelligence
          </h2>
          <p className="muted">Waiting for verified customer and account data.</p>
        </aside>
      )}
    </div>
  )
}

export default function App() {
  const [label, setLabel] = useState('')
  const [term, setTerm] = useState('')
  const [invalid, setInvalid] = useState(false)
  const [results, setResults] = useState<State<Customer[]> | null>(null)
  const [selected, setSelected] = useState(() =>
    /^#DEMO[0-9]{4}$/.test(location.hash) ? location.hash.slice(1) : '',
  )
  const [tab, setTab] = useState<Tab>('Overview')
  const [expanded, setExpanded] = useState(false)
  const request = useRef<AbortController | null>(null)
  const input = useRef<HTMLInputElement>(null)
  const guide = useRef<HTMLDialogElement>(null)
  useEffect(() => () => request.current?.abort(), [])

  function reset(value: string) {
    request.current?.abort()
    setTerm(value)
    setInvalid(false)
    setResults(null)
    setLabel('')
    setSelected('')
    setExpanded(false)
    setTab('Overview')
    if (location.hash) history.replaceState(null, '', location.pathname)
  }
  async function run(value: string) {
    const q = value.trim()
    reset(q)
    if (!validSearch(q)) {
      setInvalid(true)
      input.current?.focus()
      return
    }
    const controller = new AbortController()
    request.current = controller
    setResults({ status: 'loading' })
    try {
      const data = await search(q, controller.signal)
      if (!controller.signal.aborted) setResults({ status: 'ready', data })
    } catch (error) {
      if (!controller.signal.aborted) setResults({ status: 'error', message: errorMessage(error) })
    }
  }
  function choose(c: Customer) {
    setLabel('')
    setSelected(c.customerNumber)
    setTab('Overview')
    setExpanded(false)
    history.replaceState(null, '', '#' + c.customerNumber)
  }
  const open = !selected || expanded
  return (
    <>
      <header>
        <div className="wrap head">
          <div className="brand">
            <div className="mark">
              <img src="/tobleriq-emblem.png" alt="" />
            </div>
            <div>
              <b>ABS</b>
              <small>Intelligent Branch Workstation</small>
            </div>
          </div>
          <nav aria-label="Workspace">
            <button onClick={() => reset('')}>
              <LayoutDashboard />
              Dashboard
            </button>
            <button
              className={tab === 'Overview' ? 'current' : ''}
              onClick={() => {
                setTab('Overview')
                input.current?.focus()
              }}
            >
              <Users />
              Customers
            </button>
            <button
              className={tab === 'Accounts' ? 'current' : ''}
              disabled={!selected}
              onClick={() => setTab('Accounts')}
            >
              <Wallet />
              Accounts
            </button>
          </nav>
          <div className="row">
            <img className="word" src="/tobleriq.png" alt="ToblerIQ" />
            <div className="role">
              <CircleUser />
              Branch 001
            </div>
            <button aria-label="Guide" onClick={() => guide.current?.showModal()}>
              <CircleHelp />
            </button>
          </div>
        </div>
      </header>
      <main className="wrap">
        <div className="row between title">
          <div>
            <h1>Customer workspace</h1>
            <p className="muted">Customer inquiry &amp; relationship management</p>
          </div>
          <span className="tag">
            <ShieldCheck />
            Read-only demo
          </span>
        </div>
        <form
          className="search"
          role="search"
          onSubmit={(e) => {
            e.preventDefault()
            void run(selected || term)
          }}
        >
          <label htmlFor="query">Find a customer</label>
          <div className="field">
            <Search />
            <input
              id="query"
              ref={input}
              autoComplete="off"
              maxLength={64}
              aria-invalid={invalid}
              value={label || selected || term}
              placeholder="Demo name, ID or customer number"
              onFocus={(e) => e.target.select()}
              onChange={(e) => reset(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Escape') setExpanded(false)
              }}
            />
            {(term || selected) && (
              <button
                type="button"
                aria-label="Clear search"
                onClick={() => {
                  reset('')
                  input.current?.focus()
                }}
              >
                <X />
              </button>
            )}
            {selected && (
              <button
                type="button"
                aria-label="Show search options"
                aria-expanded={expanded}
                onClick={() => setExpanded(!expanded)}
              >
                <ChevronDown />
              </button>
            )}
          </div>
          <button className="primary" disabled={results?.status === 'loading'}>
            <Search />
            Search
          </button>
        </form>
        {open && (
          <section className="card results" aria-label="Search results">
            {invalid && (
              <p className="error feedback" role="alert">
                Enter at least two letters, a positive ID or a number like DEMO0001.
              </p>
            )}
            {results && <Feedback state={results} retry={() => void run(term)} />}
            {results?.status === 'ready' && (
              <>
                <p role="status">
                  {results.data.length
                    ? results.data.length + (results.data.length === 1 ? ' match' : ' matches')
                    : 'No matches. Try a different demo name or number.'}
                </p>
                <div className="matches">
                  {results.data.map((c) => (
                    <button key={c.customerNumber} onClick={() => choose(c)}>
                      <Avatar name={c.displayName} />
                      <span>
                        {c.displayName}
                        <small>{c.customerNumber}</small>
                      </span>
                    </button>
                  ))}
                </div>
              </>
            )}
            <div className="examples">
              Try a sample search
              {['Parker', 'DEMO0002', 'Morgan'].map((q) => (
                <button key={q} onClick={() => void run(q)}>
                  <Search />
                  {q}
                </button>
              ))}
            </div>
          </section>
        )}
        {selected ? (
          <Profile
            key={selected}
            number={selected}
            tab={tab}
            setTab={setTab}
            setLabel={setLabel}
            setResults={setResults}
          />
        ) : (
          <section className="card empty">
            <img src="/branch.svg" alt="" />
            <h2>Select a customer</h2>
            <p className="muted">
              Choose a result to view published accounts and simulated insights. Use synthetic data only.
            </p>
          </section>
        )}
        <footer className="row between">
          <div>
            <b>
              Tobler<span>IQ</span>
            </b>{' '}
            · Intelligent banking technology · Synthetic demonstration data
          </div>
          ABS v0.1
        </footer>
      </main>
      <dialog ref={guide} aria-labelledby="guide-title">
        <div className="row between">
          <h2 id="guide-title" className="row">
            <BookOpen />
            Inquiry guide
          </h2>
          <button aria-label="Close guide" onClick={() => guide.current?.close()}>
            <X />
          </button>
        </div>
        <p>
          Search by a demo name, a positive ID or a number like DEMO0001. Never enter real customer
          information.
        </p>
        <p>
          Only published accounts appear. Each joint account contributes its full visible balance once.
          Amounts are grouped by currency.
        </p>
        <p>
          Insights are simulated. Refresh reloads the selected records. No transactions or external AI
          services are enabled.
        </p>
      </dialog>
    </>
  )
}
