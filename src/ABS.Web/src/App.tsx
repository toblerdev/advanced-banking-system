import { useEffect, useRef, useState } from 'react'
import { ArrowRight, BookOpen, ChevronRight, CircleAlert, CircleHelp, CreditCard,
  Eye, LoaderCircle, LockKeyhole, PiggyBank, Search, UserRound, X } from 'lucide-react'
import { accounts, detail, errorMessage, search, validSearch, type Customer, type Link } from './inquiry'

type State<T> = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; data: T }

function Feedback({ state, retry }: { state: State<unknown>; retry: () => void }) {
  if (state.status === 'loading') return <p className="feedback" role="status"><LoaderCircle className="spin" />Loading…</p>
  if (state.status === 'error') return <div className="feedback error" role="alert">
    <CircleAlert /><span>{state.message}</span><button onClick={retry}>Retry</button>
  </div>
  return null
}

function Avatar({ name }: { name: string }) {
  return <span className="avatar" aria-hidden="true">{name.split(' ').map(part => part[0]).slice(0, 2).join('')}</span>
}

const statuses: Record<string, string> = { PE: 'Pending', OP: 'Open', DO: 'Dormant', CL: 'Closed', CA: 'Cancelled' }
function AccountList({ links }: { links: Link[] }) {
  if (!links.length) return <p className="feedback" role="status">No accounts are published for this customer.</p>
  return <ul className="accounts">{links.map(({ account: a, roleCode }) =>
    <li key={a.accountNumber}>
      <span className="accountIcon">{a.accountType === 'Savings' ? <PiggyBank /> : <CreditCard />}</span>
      <div><strong>{a.accountType}</strong><small>{a.accountNumber}</small></div>
      <div><span>{roleCode === 'PRIMARY_OWNER' ? 'Primary owner' : 'Joint owner'}</span>
        <small>{statuses[a.accountStatusCode] ?? 'Unknown status'}</small></div>
      <div className="amount"><strong>{a.currentBalance}</strong><small>{a.currencyCode}</small></div>
    </li>)}</ul>
}

function Profile({ number, close }: { number: string; close: () => void }) {
  const [person, setPerson] = useState<State<Customer>>({ status: 'loading' })
  const [links, setLinks] = useState<State<Link[]>>({ status: 'loading' })
  const [attempt, setAttempt] = useState(0)
  const title = useRef<HTMLHeadingElement>(null)
  useEffect(() => {
    const controller = new AbortController()
    const { signal } = controller
    title.current?.focus()
    async function load() {
      try {
        const data = await detail(number, signal)
        if (signal.aborted) return
        setPerson({ status: 'ready', data })
      } catch (error) {
        if (!signal.aborted) setPerson({ status: 'error', message: errorMessage(error) })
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
  }, [number, attempt])

  function retry() {
    setPerson({ status: 'loading' })
    setLinks({ status: 'loading' })
    setAttempt(attempt + 1)
  }
  const c = person.status === 'ready' ? person.data : null
  return <>
    <div className="panelHeading"><h2 ref={title} tabIndex={-1}>Customer overview</h2>
      <button className="icon" aria-label="Close customer" onClick={close}><X /></button></div>
    <Feedback state={person} retry={retry} />
    {c && <>
      <div className="identity"><Avatar name={c.displayName} />
        <div><h3>{c.displayName}</h3><small>{c.customerNumber}</small></div>
        <span className={c.customerStatusId === 2 ? 'badge active' : 'badge'}>
          {['Unknown', 'Pending', 'Active', 'Inactive', 'Deceased'][c.customerStatusId] ?? 'Unknown'}
        </span>
      </div>
      <div className="linked"><h3>Associated accounts {links.status === 'ready' && <span className="count">{links.data.length}</span>}</h3>
        <Feedback state={links} retry={retry} />
        {links.status === 'ready' && <AccountList links={links.data} />}
      </div>
    </>}
  </>
}

export default function App() {
  const [term, setTerm] = useState('')
  const [invalid, setInvalid] = useState(false)
  const [results, setResults] = useState<State<Customer[]> | null>(null)
  const [selected, setSelected] = useState('')
  const request = useRef<AbortController | null>(null)
  const input = useRef<HTMLInputElement>(null)
  const guide = useRef<HTMLDialogElement>(null)
  useEffect(() => () => request.current?.abort(), [])

  function reset(value: string) {
    request.current?.abort()
    setTerm(value)
    setInvalid(false)
    setResults(null)
    setSelected('')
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
  return <>
    <header><div className="wrap bar">
      <div className="brand"><svg width="34" height="34" viewBox="0 0 34 34" aria-hidden="true">
        <path fill="#1659d9" d="M0 5h34l-5 8H5zM12 15h10v12l-5 6-5-6z"/>
        <path fill="#00b9d5" d="M5 5l5-5h14l5 5z"/></svg>Tobler<span>IQ</span></div>
      <div className="product"><b>ABS</b> Intelligent Branch Workstation</div>
      <button className="help" onClick={() => guide.current?.showModal()}><CircleHelp /> <span>Guide</span></button>
    </div></header>
    <main className="wrap">
      <div className="pageTitle"><h1>Customer inquiry</h1><span className="preview"><Eye /> Read-only preview</span></div>
      <div className="workspace">
        <section className="panel lookup" aria-label="Customer search">
          <form role="search" onSubmit={e => { e.preventDefault(); void run(term) }}>
            <label htmlFor="query">Find a customer</label>
            <div className="field"><Search /><input id="query" type="text" ref={input} autoComplete="off" maxLength={64}
              aria-describedby="hint" aria-invalid={invalid} value={term} placeholder="Name, ID or customer number"
              onChange={e => reset(e.target.value)} />
              {term && <button type="button" className="icon" aria-label="Clear search" onClick={() => { reset(''); input.current?.focus() }}><X /></button>}
            </div>
            <p id="hint">Use synthetic demo data only.</p>
            <button className="primary" disabled={results?.status === 'loading'}>Search <ArrowRight /></button>
          </form>
          {invalid && <p className="error feedback" role="alert">Enter at least two letters, a positive ID or a number like DEMO0001.</p>}
          {!invalid && !results && <div className="examples"><h3>Try a sample search</h3>
            {['Parker', 'DEMO0002', 'Morgan'].map(q => <button key={q} onClick={() => void run(q)}>
              <Search />{q}<ChevronRight /></button>)}</div>}
          {results && <Feedback state={results} retry={() => void run(term)} />}
          {results?.status === 'ready' && <div className="matches">
            <p role="status">{results.data.length ? results.data.length + (results.data.length === 1 ? ' match' : ' matches') : 'No matches. Try a different demo name or number.'}</p>
            {results.data.map(c => <button key={c.customerNumber} aria-pressed={selected === c.customerNumber}
              onClick={() => setSelected(c.customerNumber)}>
              <Avatar name={c.displayName} /><span>{c.displayName}<small>{c.customerNumber}</small></span><ChevronRight />
            </button>)}</div>}
        </section>
        <section className="panel overview" aria-label="Selected customer">
          {selected ? <Profile key={selected} number={selected} close={() => { setSelected(''); input.current?.focus() }} /> :
            <><div className="panelHeading"><h2>Customer overview</h2><UserRound /></div>
              <div className="empty"><img src="/branch.svg" alt="" />
                <h3>Select a customer</h3><p>Choose a search result to view customer details and associated accounts.</p>
              </div></>}
        </section>
      </div>
      <footer><LockKeyhole /> Synthetic data only <span>·</span> Transactions are disabled</footer>
    </main>
    <dialog ref={guide} aria-labelledby="guide-title">
      <div className="panelHeading"><h2 id="guide-title"><BookOpen /> Inquiry guide</h2>
        <button className="icon" aria-label="Close guide" onClick={() => guide.current?.close()}><X /></button></div>
      <div className="instructions"><p>Search by part of a demo name, a positive customer ID or a full number such as DEMO0001. Never enter real customer information.</p>
        <p>Select a result to see its status, published accounts and ownership roles. Joint owners’ identities stay private.</p>
        <p>Only published records appear. You can’t create customers, open accounts or move funds in this preview.</p></div>
    </dialog>
  </>
}
