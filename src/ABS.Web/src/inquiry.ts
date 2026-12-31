export type Customer = {
  customerNumber: string
  displayName: string
  customerStatusId: number
}

export type Link = {
  account: {
    accountNumber: string
    accountType: string
    accountStatusCode: string
    currentBalance: string
    currencyCode: string
  }
  roleCode: 'PRIMARY_OWNER' | 'JOINT_OWNER'
}

export function validSearch(term: string) {
  if (term.length > 64) return false
  if (/^[0-9]+$/.test(term)) {
    const id = BigInt(term)
    return id > 0n && id <= 9223372036854775807n
  }
  return (
    /^DEMO[0-9]{4}$/i.test(term) || (/^[a-z ]+$/i.test(term) && term.replaceAll(' ', '').length >= 2)
  )
}

class RequestError extends Error {}

async function read(path: string, signal: AbortSignal): Promise<unknown> {
  const response = await fetch('/api/preview/customers' + path, {
    signal: AbortSignal.any([signal, AbortSignal.timeout(12000)]),
    credentials: 'omit',
    cache: 'no-store',
    referrerPolicy: 'no-referrer',
  })
  if (response.status === 429) throw new RequestError('Request limit reached. Try again in a minute.')
  if (response.status === 404)
    throw new RequestError('This record is no longer available. Search again.')
  if (!response.ok) throw new Error()
  return response.json()
}

export function errorMessage(error: unknown) {
  return error instanceof RequestError
    ? error.message
    : 'Unable to load data. Check the connection and try again.'
}

function customer(value: unknown): Customer {
  const c = value as Customer
  if (
    typeof c?.customerNumber !== 'string' ||
    !/^DEMO[0-9]{4}$/.test(c.customerNumber) ||
    typeof c.displayName !== 'string' ||
    !c.displayName.trim() ||
    !Number.isInteger(c.customerStatusId)
  ) {
    throw new Error()
  }
  // Only business numbers are used for routing. Never convert Int64 lookup IDs to JS numbers.
  return {
    customerNumber: c.customerNumber,
    displayName: c.displayName,
    customerStatusId: c.customerStatusId,
  }
}

export async function search(term: string, signal: AbortSignal) {
  const data = await read('?q=' + encodeURIComponent(term), signal)
  if (!Array.isArray(data) || data.length > 10) throw new Error()
  return data.map(customer)
}

export async function detail(number: string, signal: AbortSignal) {
  const result = customer(await read('/' + number, signal))
  if (result.customerNumber !== number) throw new Error()
  return result
}

export async function accounts(number: string, signal: AbortSignal): Promise<Link[]> {
  const data = await read('/' + number + '/accounts', signal)
  if (!Array.isArray(data)) throw new Error()
  for (const link of data) {
    const a = link?.account
    if (
      typeof a?.accountNumber !== 'string' ||
      !['Checking', 'Savings'].includes(a.accountType) ||
      typeof a.accountStatusCode !== 'string' ||
      typeof a.currencyCode !== 'string' ||
      typeof a.currentBalance !== 'string' ||
      !/^-?\d+(\.\d+)?$/.test(a.currentBalance) ||
      !['PRIMARY_OWNER', 'JOINT_OWNER'].includes(link.roleCode)
    )
      throw new Error()
  }
  if (new Set(data.map((link) => link.account.accountNumber)).size !== data.length) throw new Error()
  return data
}
