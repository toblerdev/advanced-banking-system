import type { Link } from './inquiry'

// Preserve the scale sent by the API. Never convert the balance to floating point.
export function balances(links: Link[]) {
  const seen = new Set<string>()
  const groups = new Map<string, Link['account'][]>()
  for (const { account } of links) {
    if (seen.has(account.accountNumber)) continue
    seen.add(account.accountNumber)
    const currency = account.currencyCode
    const group = groups.get(currency) ?? []
    group.push(account)
    groups.set(currency, group)
  }
  return Array.from(groups, ([currency, group]) => {
    const scale = Math.max(...group.map((a) => a.currentBalance.split('.')[1]?.length ?? 0))
    function sum(type: string) {
      return group
        .filter((a) => a.accountType === type)
        .reduce((total, a) => {
          const [integer, fraction = ''] = a.currentBalance.split('.')
          return total + BigInt(integer + fraction.padEnd(scale, '0'))
        }, 0n)
    }
    const checking = sum('Checking')
    const savings = sum('Savings')
    const total = checking + savings
    const share =
      total > 0n && savings >= 0n && checking >= 0n
        ? Number((100n * savings + total / 2n) / total)
        : null
    function format(value: bigint) {
      const digits = (value < 0n ? -value : value).toString().padStart(scale + 1, '0')
      const whole = scale ? digits.slice(0, -scale) : digits
      return (
        (value < 0n ? '-' : '') +
        (currency === 'USD' ? '$' : currency + ' ') +
        BigInt(whole).toLocaleString('en-US') +
        (scale ? '.' + digits.slice(-scale) : '')
      )
    }
    return {
      currency,
      share,
      positiveSavings: savings > 0n,
      total: format(total),
      checking: group.some((a) => a.accountType === 'Checking') ? format(checking) : '—',
      savings: group.some((a) => a.accountType === 'Savings') ? format(savings) : '—',
    }
  })
}

export type Balance = ReturnType<typeof balances>[number]
